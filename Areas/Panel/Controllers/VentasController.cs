using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Areas.Panel.Controllers;

public class LineaDevueltaForm
{
    public int LineaId { get; set; }
    public decimal Cantidad { get; set; }
    public bool Danado { get; set; }
    public List<string> Seriales { get; set; } = [];
}

[Solo(Rol.Dueno, Rol.Cajero)]
public class VentasController(TiendaContext db, VentaService ventas) : PanelController
{
    private IQueryable<Venta> Visibles => EsDueno ? db.Ventas : db.Ventas.Where(v => v.Turno!.UsuarioId == UsuarioId && v.Turno.CerradoEn == null);

    public async Task<IActionResult> Index(DateOnly? desde, DateOnly? hasta, int? numero)
    {
        var (a, b) = (desde ?? Formato.Hoy.AddDays(-6), hasta ?? Formato.Hoy);
        var (ia, ib) = (Formato.InicioUtc(a), Formato.InicioUtc(b.AddDays(1)));
        var q = Visibles.AsNoTracking().Include(v => v.Usuario).Include(v => v.Pagos).AsQueryable();
        q = numero != null ? q.Where(v => v.Numero == numero) : q.Where(v => v.Fecha >= ia && v.Fecha < ib);
        (ViewBag.Desde, ViewBag.Hasta) = (a, b);
        return View(await q.OrderByDescending(v => v.Numero).Take(300).ToListAsync());
    }

    public async Task<IActionResult> Detalle(int id, bool nueva = false)
    {
        var v = await Visibles.AsNoTracking().Include(x => x.Lineas).ThenInclude(l => l.Seriales).Include(x => x.Pagos).Include(x => x.Usuario).Include(x => x.Cliente)
            .Include(x => x.Turno).Include(x => x.Devoluciones).Include(x => x.Pedido).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id);
        ViewBag.Nueva = nueva;
        return v == null ? NotFound() : View(v);
    }

    [HttpPost]
    public async Task<IActionResult> Anular(int id, string motivo)
    {
        await ventas.AnularAsync(id, motivo, UsuarioId, Rol);
        Avisar("Venta anulada. Los productos volvieron al inventario.");
        return Ir("Detalle", id: id);
    }

    [HttpPost]
    public async Task<IActionResult> Devolver(int id, List<LineaDevueltaForm>? lineas, bool domicilio, MedioPago medio, string motivo)
    {
        var items = (lineas ?? []).Select(l => new ItemDevuelto(l.LineaId, l.Seriales.Count > 0 ? l.Seriales.Count : l.Cantidad, !l.Danado, l.Seriales)).ToList();
        await ventas.DevolverAsync(id, items, domicilio, medio, motivo, UsuarioId, Rol);
        Avisar("Devolución registrada.");
        return Ir("Detalle", id: id);
    }
}
