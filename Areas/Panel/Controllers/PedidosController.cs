using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Areas.Panel.Controllers;

public class PedidosController(TiendaContext db, PedidoService pedidos, VentaService ventas) : PanelController
{
    public async Task<IActionResult> Index(string filtro = "abiertos")
    {
        var q = db.Pedidos.AsNoTracking().Include(p => p.Cliente).Include(p => p.Lineas).AsQueryable();
        q = filtro == "abiertos" ? q.Where(p => p.Estado < EstadoPedido.Entregado).OrderBy(p => p.Id) : q.Where(p => p.Estado >= EstadoPedido.Entregado).OrderByDescending(p => p.Id);
        ViewBag.Filtro = filtro;
        return View(await q.Take(200).ToListAsync());
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var p = await db.Pedidos.AsNoTracking().Include(x => x.Cliente).Include(x => x.Lineas).ThenInclude(l => l.Variante!.Producto).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        var ids = p.Lineas.Where(l => l.Variante!.Producto!.UsaSerial).Select(l => l.VarianteId).ToList();
        ViewBag.Seriales = (await db.Seriales.AsNoTracking().Where(s => ids.Contains(s.VarianteId) && s.Estado == EstadoSerial.Disponible).OrderBy(s => s.Serial).ToListAsync()).ToLookup(s => s.VarianteId, s => s.Serial);
        ViewBag.VentaId = await db.Ventas.Where(v => v.PedidoId == id).Select(v => (int?)v.Id).FirstOrDefaultAsync();
        return View(p);
    }

    [HttpPost]
    public async Task<IActionResult> Avanzar(int id, EstadoPedido desde)
    {
        if (Rol == Rol.Bodega && desde != EstadoPedido.Confirmado) throw new ReglaException("Bodega solo prepara pedidos confirmados.");
        await pedidos.AvanzarAsync(id, desde);
        Avisar("Pedido actualizado.");
        return Ir("Detalle", id: id);
    }

    [HttpPost, Solo(Rol.Dueno, Rol.Cajero)]
    public async Task<IActionResult> Cancelar(int id, string motivo)
    {
        await pedidos.CancelarAsync(id, motivo);
        Avisar("Pedido cancelado. Los productos quedaron disponibles.");
        return Ir("Detalle", id: id);
    }

    [HttpPost, Solo(Rol.Dueno, Rol.Cajero)]
    public async Task<IActionResult> Cobrar(int id, MedioPago medio, decimal recibido, Dictionary<int, List<string>>? seriales)
    {
        var total = await db.Pedidos.Where(p => p.Id == id).Select(p => p.Total).FirstOrDefaultAsync();
        var v = await ventas.CobrarPedidoAsync(id, new(medio, medio == MedioPago.Efectivo ? recibido : total), seriales ?? [], UsuarioId);
        Avisar($"Pago registrado en la venta {v.Numero}.");
        return Ir("Detalle", id: id);
    }
}
