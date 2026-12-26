using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

public record DatosMovimiento(int VarianteId, TipoMovimiento Tipo, decimal Cantidad, decimal Costo, string Motivo,
    int? ProveedorId = null, string? Lote = null, DateOnly? Vence = null, int? LoteId = null, List<string>? Seriales = null);

/// <summary>
/// Único lugar que cambia existencias. Cada cambio es una actualización condicional en la base:
/// si no alcanza, no se modifica nada, aunque lleguen dos ventas a la vez.
/// </summary>
public class InventarioService(TiendaContext db)
{
    public async Task RegistrarAsync(DatosMovimiento d, int usuarioId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var v = await BuscarAsync(d.VarianteId);
        ValidarCantidad(v, d.Cantidad);
        var motivo = (d.Motivo ?? "").Trim();
        if (d.Tipo is TipoMovimiento.Venta or TipoMovimiento.Devolucion)
            throw new ReglaException("Las ventas y devoluciones se registran desde la caja.");
        if (d.Tipo != TipoMovimiento.Entrada && motivo == "") throw new ReglaException("Escribe el motivo del ajuste.");
        if (d.Costo < 0) throw new ReglaException("El costo no puede ser negativo.");

        if (d.Tipo is TipoMovimiento.Entrada or TipoMovimiento.Sobrante)
        {
            int? loteId = null;
            if (v.Producto!.UsaLotes)
            {
                if (d.Vence is not { } vence) throw new ReglaException("Escribe la fecha de vencimiento.");
                loteId = await SumarLoteAsync(v.Id, (d.Lote ?? "").Trim(), vence, d.Cantidad);
            }
            if (v.Producto.UsaSerial) await AgregarSerialesAsync(v, d);
            var costo = d.Tipo == TipoMovimiento.Entrada ? d.Costo : v.Costo;
            await SumarAsync(v.Id, d.Cantidad, costo);
            Anotar(v.Id, d.Tipo, d.Cantidad, costo, motivo, usuarioId, loteId, proveedorId: d.ProveedorId);
        }
        else
        {
            if (v.Producto!.UsaLotes) await RestarLoteAsync(v.Id, d.LoteId, d.Cantidad);
            if (v.Producto.UsaSerial) await DarDeBajaAsync(v, d);
            if (!await RestarAsync(v.Id, d.Cantidad)) throw new ReglaException(await ExplicarFaltanteAsync(v.Id));
            Anotar(v.Id, d.Tipo, -d.Cantidad, v.Costo, motivo, usuarioId, v.Producto.UsaLotes ? d.LoteId : null);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    // ── Operaciones que usan ventas y pedidos, dentro de su propia transacción ──

    public async Task<Variante> BuscarAsync(int id) =>
        await db.Variantes.AsNoTracking().Include(v => v.Producto).FirstOrDefaultAsync(v => v.Id == id)
        ?? throw new ReglaException("Ese producto ya no existe.");

    public static void ValidarCantidad(Variante v, decimal cantidad)
    {
        if (cantidad <= 0 || cantidad > 1_000_000) throw new ReglaException($"Revisa la cantidad de {v.NombreCompleto}.");
        if (v.Producto!.Medida == "" && cantidad != Math.Floor(cantidad))
            throw new ReglaException($"{v.NombreCompleto} se vende por unidades completas.");
        if (cantidad != Math.Round(cantidad, 3)) throw new ReglaException("Usa máximo tres decimales.");
    }

    public async Task ReservarAsync(Variante v, decimal cantidad)
    {
        var hecho = await db.Variantes.Where(x => x.Id == v.Id && x.Existencias - x.Reservado >= cantidad)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Reservado, x => x.Reservado + cantidad)) == 1;
        if (!hecho || v.Producto!.UsaLotes && await VigentesAsync(v.Id) < (await BuscarAsync(v.Id)).Reservado)
            throw new ReglaException(await ExplicarFaltanteAsync(v.Id, hecho ? cantidad : 0));
    }

    public Task LiberarAsync(int varianteId, decimal cantidad) =>
        db.Variantes.Where(x => x.Id == varianteId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Reservado, x => x.Reservado - cantidad));

    /// <summary>Saca de existencias lo vendido. Devuelve el costo y los lotes usados.</summary>
    public async Task<(decimal Costo, List<(int? LoteId, decimal Cantidad)> Partes)> SacarVentaAsync(
        Variante v, decimal cantidad, bool estabaReservado)
    {
        var hecho = estabaReservado
            ? await db.Variantes.Where(x => x.Id == v.Id && x.Reservado >= cantidad).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Existencias, x => x.Existencias - cantidad)
                .SetProperty(x => x.Reservado, x => x.Reservado - cantidad)) == 1
            : await RestarAsync(v.Id, cantidad);
        if (!hecho) throw new ReglaException(await ExplicarFaltanteAsync(v.Id));

        var actual = await BuscarAsync(v.Id);
        if (!v.Producto!.UsaLotes) return (actual.Costo, [(null, cantidad)]);

        var hoy = Formato.Hoy;
        var lotes = await db.Lotes.AsNoTracking().Where(l => l.VarianteId == v.Id && l.Cantidad > 0 && l.Vence >= hoy)
            .OrderBy(l => l.Vence).ThenBy(l => l.Id).ToListAsync();
        var vigentes = lotes.Sum(l => l.Cantidad);
        if (vigentes < cantidad || !estabaReservado && vigentes - cantidad < actual.Reservado)
            throw new ReglaException($"No hay suficiente {v.NombreCompleto} sin vencer.");

        List<(int?, decimal)> partes = [];
        var falta = cantidad;
        foreach (var l in lotes)
        {
            if (falta == 0) break;
            var q = Math.Min(falta, l.Cantidad);
            await RestarLoteAsync(v.Id, l.Id, q);
            partes.Add((l.Id, q));
            falta -= q;
        }
        return (actual.Costo, partes);
    }

    /// <summary>Vuelve a entrar algo vendido, al mismo costo y a los mismos lotes.</summary>
    public async Task ReingresarAsync(VentaLinea linea, decimal cantidad, bool danado, string motivo, int usuarioId)
    {
        await SumarAsync(linea.VarianteId, cantidad, linea.Costo);
        var pendientes = await db.Movimientos
            .Where(m => m.VentaId == linea.VentaId && m.VarianteId == linea.VarianteId && m.LoteId != null)
            .GroupBy(m => m.LoteId).Select(g => new { g.Key, Fuera = -g.Sum(x => x.Cantidad) })
            .Where(g => g.Fuera > 0).ToListAsync();
        List<(int? LoteId, decimal Cantidad)> partes = [];
        var falta = cantidad;
        foreach (var p in pendientes.TakeWhile(_ => falta > 0))
        {
            var q = Math.Min(falta, p.Fuera);
            await db.Lotes.Where(l => l.Id == p.Key).ExecuteUpdateAsync(s => s.SetProperty(l => l.Cantidad, l => l.Cantidad + q));
            partes.Add((p.Key, q));
            falta -= q;
        }
        if (falta > 0) partes.Add((null, falta));

        foreach (var (lote, q) in partes)
        {
            Anotar(linea.VarianteId, TipoMovimiento.Devolucion, q, linea.Costo, motivo, usuarioId, lote, linea.VentaId);
            if (!danado) continue;
            if (lote != null) await RestarLoteAsync(linea.VarianteId, lote, q);
            if (!await RestarAsync(linea.VarianteId, q)) throw new ReglaException("No se pudo registrar el daño. Intenta de nuevo.");
            // Sin VentaId: el daño ya no hace parte de lo que esa venta puede devolver
            Anotar(linea.VarianteId, TipoMovimiento.Dano, -q, linea.Costo, motivo, usuarioId, lote);
        }
    }

    public void Anotar(int varianteId, TipoMovimiento tipo, decimal cantidad, decimal costo, string motivo,
        int usuarioId, int? loteId = null, int? ventaId = null, int? proveedorId = null) =>
        db.Movimientos.Add(new Movimiento
        {
            VarianteId = varianteId, Tipo = tipo, Cantidad = cantidad, Costo = costo, Motivo = motivo,
            UsuarioId = usuarioId, LoteId = loteId, VentaId = ventaId, ProveedorId = proveedorId
        });

    // ── Detalles ──

    private Task SumarAsync(int id, decimal q, decimal costo) =>
        db.Variantes.Where(x => x.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Costo, x => (x.Existencias * x.Costo + q * costo) / (x.Existencias + q))
            .SetProperty(x => x.Existencias, x => x.Existencias + q));

    private async Task<bool> RestarAsync(int id, decimal q) =>
        await db.Variantes.Where(x => x.Id == id && x.Existencias - x.Reservado >= q)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Existencias, x => x.Existencias - q)) == 1;

    private async Task<int> SumarLoteAsync(int varianteId, string codigo, DateOnly vence, decimal q)
    {
        var lote = await db.Lotes.AsNoTracking()
            .FirstOrDefaultAsync(l => l.VarianteId == varianteId && l.Codigo == codigo && l.Vence == vence);
        if (lote == null)
        {
            lote = new Lote { VarianteId = varianteId, Codigo = codigo, Vence = vence, Cantidad = q };
            db.Lotes.Add(lote);
            await db.SaveChangesAsync();
        }
        else await db.Lotes.Where(l => l.Id == lote.Id).ExecuteUpdateAsync(s => s.SetProperty(l => l.Cantidad, l => l.Cantidad + q));
        return lote.Id;
    }

    private async Task RestarLoteAsync(int varianteId, int? loteId, decimal q)
    {
        if (loteId == null) throw new ReglaException("Elige el lote.");
        if (await db.Lotes.Where(l => l.Id == loteId && l.VarianteId == varianteId && l.Cantidad >= q)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.Cantidad, l => l.Cantidad - q)) != 1)
            throw new ReglaException("Ese lote no tiene esa cantidad.");
    }

    private async Task<decimal> VigentesAsync(int id)
    {
        var hoy = Formato.Hoy;
        return await db.Lotes.Where(l => l.VarianteId == id && l.Vence >= hoy).SumAsync(l => (decimal?)l.Cantidad) ?? 0;
    }

    /// <summary>Cuánto se puede vender ahora mismo: sin reservas ni lotes vencidos.</summary>
    public async Task<Dictionary<int, decimal>> DisponiblesAsync(IReadOnlyCollection<Variante> variantes)
    {
        var hoy = Formato.Hoy;
        var conLote = variantes.Where(v => v.Producto!.UsaLotes).Select(v => v.Id).ToList();
        var vigentes = conLote.Count == 0 ? [] : await db.Lotes.Where(l => conLote.Contains(l.VarianteId) && l.Vence >= hoy)
            .GroupBy(l => l.VarianteId).ToDictionaryAsync(g => g.Key, g => g.Sum(l => l.Cantidad));
        return variantes.ToDictionary(v => v.Id, v => Math.Max(0,
            (v.Producto!.UsaLotes ? Math.Min(vigentes.GetValueOrDefault(v.Id), v.Existencias) : v.Existencias) - v.Reservado));
    }

    private async Task<string> ExplicarFaltanteAsync(int id, decimal propio = 0)
    {
        var v = await BuscarAsync(id);
        v.Reservado -= propio;
        var libre = (await DisponiblesAsync([v]))[id];
        var texto = $"Solo hay {Formato.Cantidad(libre, v.Producto!.Medida)} disponibles de {v.NombreCompleto}.";
        return v.Reservado > 0 ? texto + $" Otros {Formato.Cantidad(v.Reservado, v.Producto.Medida)} están reservados en pedidos." : texto;
    }

    private async Task AgregarSerialesAsync(Variante v, DatosMovimiento d)
    {
        var lista = Limpiar(d.Seriales);
        if (lista.Count != d.Cantidad) throw new ReglaException($"Escribe {Formato.Cantidad(d.Cantidad)} seriales distintos.");
        var repetido = await db.Seriales.Where(s => s.VarianteId == v.Id && lista.Contains(s.Serial)).Select(s => s.Serial).FirstOrDefaultAsync();
        if (repetido != null) throw new ReglaException($"El serial {repetido} ya está registrado.");
        db.Seriales.AddRange(lista.Select(s => new UnidadSerial { VarianteId = v.Id, Serial = s }));
    }

    private async Task DarDeBajaAsync(Variante v, DatosMovimiento d)
    {
        var lista = Limpiar(d.Seriales);
        if (lista.Count != d.Cantidad) throw new ReglaException($"Escribe {Formato.Cantidad(d.Cantidad)} seriales distintos.");
        var n = await db.Seriales.Where(s => s.VarianteId == v.Id && lista.Contains(s.Serial) && s.Estado == EstadoSerial.Disponible)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Estado, EstadoSerial.Baja));
        if (n != lista.Count) throw new ReglaException("Alguno de esos seriales no está disponible.");
    }

    public static List<string> Limpiar(IEnumerable<string>? seriales) =>
        (seriales ?? []).Select(s => s.Trim().ToUpperInvariant()).Where(s => s != "").Distinct().ToList();
}
