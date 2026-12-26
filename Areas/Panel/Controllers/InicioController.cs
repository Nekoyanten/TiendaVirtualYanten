using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Areas.Panel.Controllers;

public record InicioVista(Reporte Reporte, int Periodo, List<Variante> PorAgotarse, List<Lote> PorVencer, int PedidosNuevos, List<string> Pendientes);

public class InicioController(TiendaContext db, ReporteService reportes, NegocioService negocios) : PanelController
{
    public async Task<IActionResult> Index(int dias = 14)
    {
        if (Rol == Rol.Cajero) return Ir("Index", "Caja");
        if (Rol == Rol.Bodega) return Ir("Index", "Inventario");
        dias = dias is 7 or 30 ? dias : 14;
        var limite = Formato.Hoy.AddDays(15);
        return View(new InicioVista(await reportes.CrearAsync(Formato.Hoy.AddDays(1 - dias), Formato.Hoy), dias,
            await db.Variantes.AsNoTracking().Include(v => v.Producto).Where(v => v.Activa && v.Producto!.Activo && v.Existencias - v.Reservado <= v.StockMinimo)
                .OrderBy(v => v.Existencias - v.Reservado).Take(6).ToListAsync(),
            await db.Lotes.AsNoTracking().Include(l => l.Variante!.Producto).Where(l => l.Cantidad > 0 && l.Vence <= limite).OrderBy(l => l.Vence).Take(6).ToListAsync(),
            await db.Pedidos.CountAsync(p => p.Estado == EstadoPedido.Nuevo), await negocios.PendientesAsync()));
    }

    [Solo(Rol.Dueno)]
    public async Task<IActionResult> Csv(DateOnly? desde, DateOnly? hasta)
    {
        var (a, b) = (desde ?? Formato.Hoy.AddDays(-29), hasta ?? Formato.Hoy);
        if (b < a || b.DayNumber - a.DayNumber > 366) throw new ReglaException("Elige un periodo de hasta un año.");
        return File(await reportes.CsvAsync(a, b), "text/csv", $"ventas-{a:yyyy-MM-dd}-{b:yyyy-MM-dd}.csv");
    }
}
