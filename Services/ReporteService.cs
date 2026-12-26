using System.Text;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

public record DiaVenta(DateOnly Dia, decimal Total);
public record Vendido(string Nombre, decimal Cantidad, string Medida, decimal Total);
public record Reporte(List<DiaVenta> Dias, decimal Total, int Ventas, decimal Ganancia, decimal BaseNeta,
    List<(MedioPago Medio, decimal Total)> Medios, List<Vendido> MasVendidos)
{
    public decimal Ticket => Ventas == 0 ? 0 : Dinero.APeso(Total / Ventas);
}

public class ReporteService(TiendaContext db)
{
    public async Task<Reporte> CrearAsync(DateOnly desde, DateOnly hasta)
    {
        var (a, b) = (Formato.InicioUtc(desde), Formato.InicioUtc(hasta.AddDays(1)));
        var ventas = await db.Ventas.Where(v => v.Fecha >= a && v.Fecha < b)
            .Select(v => new { v.Fecha, v.Total, v.Base, v.Anulada, Costo = v.Lineas.Sum(l => l.Costo * l.Cantidad) }).ToListAsync();
        // Una devolución resta en el día en que ocurre
        var devueltas = await db.Devoluciones.Where(d => d.Fecha >= a && d.Fecha < b)
            .Select(d => new { d.Fecha, Total = d.Efectivo + d.OtrosMedios, d.Base, d.Costo }).ToListAsync();

        var porDia = ventas.Select(v => (v.Fecha, v.Total)).Concat(devueltas.Select(d => (d.Fecha, Total: -d.Total)))
            .GroupBy(x => DateOnly.FromDateTime(Formato.HoraColombia(x.Fecha))).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        var dias = Enumerable.Range(0, hasta.DayNumber - desde.DayNumber + 1).Select(desde.AddDays)
            .Select(d => new DiaVenta(d, porDia.GetValueOrDefault(d))).ToList();

        var medios = await db.Pagos.Where(p => p.Venta!.Fecha >= a && p.Venta.Fecha < b)
            .GroupBy(p => p.Medio).Select(g => new { g.Key, Total = g.Sum(p => p.Valor) }).ToListAsync();
        var top = await db.VentaLineas.Where(l => l.Venta!.Fecha >= a && l.Venta.Fecha < b && l.Cantidad > l.CantidadDevuelta)
            .GroupBy(l => new { l.VarianteId, l.Descripcion, l.Medida })
            .Select(g => new { g.Key, Q = g.Sum(l => l.Cantidad - l.CantidadDevuelta), T = g.Sum(l => l.Total - l.TotalDevuelto) })
            .OrderByDescending(g => g.T).Take(5).ToListAsync();

        var baseNeta = ventas.Sum(v => v.Base) - devueltas.Sum(d => d.Base);
        var costo = ventas.Sum(v => v.Costo) - devueltas.Sum(d => d.Costo);
        return new(dias, dias.Sum(d => d.Total), ventas.Count(v => !v.Anulada), baseNeta - costo, baseNeta,
            medios.OrderByDescending(m => m.Total).Select(m => (m.Key, m.Total)).ToList(),
            top.Select(t => new Vendido(t.Key.Descripcion, t.Q, t.Key.Medida, t.T)).ToList());
    }

    public async Task<byte[]> CsvAsync(DateOnly desde, DateOnly hasta)
    {
        var (a, b) = (Formato.InicioUtc(desde), Formato.InicioUtc(hasta.AddDays(1)));
        var ventas = await db.Ventas.AsNoTracking().Include(v => v.Lineas).Include(v => v.Pagos).Include(v => v.Cliente).AsSplitQuery()
            .Where(v => v.Fecha >= a && v.Fecha < b).OrderBy(v => v.Numero).ToListAsync();
        var s = new StringBuilder();
        s.AppendLine("Venta;Fecha;Anulada;Tipo documento;Documento;Cliente;Producto;Cantidad;Precio;Descuento;Impuesto;Base;Valor impuesto;Total línea;Devuelto;Domicilio de la venta;Redondeo de la venta;Total de la venta;Medios de pago");
        foreach (var v in ventas)
            foreach (var l in v.Lineas)
                s.AppendLine(string.Join(';', new[]
                {
                    v.Numero.ToString(), Formato.HoraColombia(v.Fecha).ToString("yyyy-MM-dd HH:mm"), v.Anulada ? "Sí" : "No",
                    v.Cliente?.TipoDocumento is { Length: > 0 } t ? t : "Consumidor final", v.Cliente?.Documento is { Length: > 0 } d ? d : "222222222222",
                    v.Cliente?.Nombre ?? "Consumidor final", l.Descripcion, N(l.Cantidad), N(l.Precio), N(l.Descuento), l.Impuesto.Texto(),
                    N(l.Base), N(l.ValorImpuesto), N(l.Total), N(l.TotalDevuelto), N(v.Domicilio), N(v.Redondeo), N(v.Total),
                    string.Join(" + ", v.Pagos.Select(p => p.Medio))
                }.Select(Celda)));
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(s.ToString())];
    }

    private static string N(decimal v) => v.ToString("0.###").Replace('.', ',');

    /// <summary>Escapa comillas y evita que Excel ejecute como fórmula un texto escrito por alguien.</summary>
    public static string Celda(string v)
    {
        if (v.Length > 0 && "=+-@\t\r".Contains(v[0]) && !decimal.TryParse(v.Replace(',', '.'), out _)) v = "'" + v;
        return v.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? '"' + v.Replace("\"", "\"\"") + '"' : v;
    }
}
