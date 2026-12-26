using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

public record ResumenTurno(decimal Base, decimal Ventas, decimal Ingresos, decimal Retiros, decimal Devoluciones)
{
    public decimal Esperado => Base + Ventas + Ingresos - Retiros - Devoluciones;
}

public class CajaService(TiendaContext db)
{
    public Task<Turno?> AbiertoAsync(int usuarioId) =>
        db.Turnos.AsNoTracking().Include(t => t.Usuario).FirstOrDefaultAsync(t => t.UsuarioId == usuarioId && t.CerradoEn == null);

    public async Task AbrirAsync(int usuarioId, decimal valorBase)
    {
        if (valorBase < 0) throw new ReglaException("La base no puede ser negativa.");
        if (await AbiertoAsync(usuarioId) != null) throw new ReglaException("Ya tienes un turno abierto.");
        db.Turnos.Add(new Turno { UsuarioId = usuarioId, Base = valorBase });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new ReglaException("Ya tienes un turno abierto."); }
    }

    /// <summary>Bloquea el turno abierto hasta terminar la transacción.</summary>
    public async Task<Turno?> BloquearAsync(int usuarioId)
    {
        var id = await db.Turnos.Where(t => t.UsuarioId == usuarioId && t.CerradoEn == null).Select(t => (int?)t.Id).FirstOrDefaultAsync();
        return id == null ? null : await BloquearTurnoAsync(id.Value);
    }

    public async Task<Turno?> BloquearTurnoAsync(int id)
    {
        var n = await db.Turnos.Where(t => t.Id == id && t.CerradoEn == null).ExecuteUpdateAsync(s => s.SetProperty(t => t.Version, t => t.Version + 1));
        return n == 0 ? null : await db.Turnos.AsNoTracking().FirstAsync(t => t.Id == id);
    }

    public async Task<ResumenTurno> ResumenAsync(Turno t)
    {
        var ventas = await db.Pagos.Where(p => p.Venta!.TurnoId == t.Id && p.Medio == MedioPago.Efectivo).SumAsync(p => (decimal?)p.Valor) ?? 0;
        var ingresos = await db.MovimientosCaja.Where(m => m.TurnoId == t.Id && m.Valor > 0).SumAsync(m => (decimal?)m.Valor) ?? 0;
        var retiros = await db.MovimientosCaja.Where(m => m.TurnoId == t.Id && m.Valor < 0).SumAsync(m => (decimal?)m.Valor) ?? 0;
        var devueltos = await db.Devoluciones.Where(d => d.TurnoId == t.Id).SumAsync(d => (decimal?)d.Efectivo) ?? 0;
        return new(t.Base, ventas, ingresos, -retiros, devueltos);
    }

    public async Task<decimal> EsperadoAsync(Turno t) => (await ResumenAsync(t)).Esperado;

    public async Task MoverAsync(int usuarioId, bool esRetiro, decimal valor, string motivo)
    {
        if (valor <= 0) throw new ReglaException("Escribe un valor mayor que cero.");
        if (string.IsNullOrWhiteSpace(motivo)) throw new ReglaException("Escribe el motivo.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var t = await BloquearAsync(usuarioId) ?? throw new ReglaException("No tienes un turno abierto.");
        if (esRetiro && valor > await EsperadoAsync(t)) throw new ReglaException("No hay tanto efectivo en la caja.");
        db.MovimientosCaja.Add(new MovimientoCaja { TurnoId = t.Id, Valor = esRetiro ? -valor : valor, Motivo = motivo.Trim() });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    /// <summary>
    /// Cierra el turno. Si el conteo no cuadra y no hay motivo, no cierra y avisa la diferencia:
    /// así el cajero cuenta antes de conocer el valor esperado.
    /// </summary>
    public async Task<(bool Cerrado, decimal Diferencia, int TurnoId)> CerrarAsync(int usuarioId, decimal contado, string? motivo)
    {
        if (contado < 0) throw new ReglaException("El conteo no puede ser negativo.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var t = await BloquearAsync(usuarioId) ?? throw new ReglaException("No tienes un turno abierto.");
        var esperado = await EsperadoAsync(t);
        var diferencia = contado - esperado;
        if (diferencia != 0 && string.IsNullOrWhiteSpace(motivo)) return (false, diferencia, t.Id);
        await db.Turnos.Where(x => x.Id == t.Id).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.CerradoEn, DateTime.UtcNow).SetProperty(x => x.Contado, contado)
            .SetProperty(x => x.Esperado, esperado).SetProperty(x => x.MotivoDiferencia, (motivo ?? "").Trim()));
        db.Auditorias.Add(new Auditoria { UsuarioId = usuarioId, Accion = "Cerró un turno", Detalle = $"Esperado {Formato.Pesos(esperado)}, contado {Formato.Pesos(contado)}. {motivo}" });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, diferencia, t.Id);
    }
}
