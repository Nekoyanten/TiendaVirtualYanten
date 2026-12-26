using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Areas.Panel.Controllers;

public record CajaVista(Turno? Turno, List<Pedido> PorCobrar, decimal DescuentoMaximo);

[Solo(Rol.Dueno, Rol.Cajero)]
public class CajaController(TiendaContext db, CajaService caja, VentaService ventas, InventarioService inventario) : PanelController
{
    public async Task<IActionResult> Index() => View(new CajaVista(await caja.AbiertoAsync(UsuarioId),
        await db.Pedidos.AsNoTracking().Include(p => p.Cliente).Where(p => !p.Pagado && p.Estado < EstadoPedido.Entregado).OrderBy(p => p.Id).Take(20).ToListAsync(),
        EsDueno ? 100 : Actual.Negocio!.DescuentoMaxCajero));

    [HttpPost]
    public async Task<IActionResult> Abrir(decimal valorBase)
    {
        await caja.AbrirAsync(UsuarioId, valorBase);
        return Ir("Index");
    }

    public async Task<IActionResult> Buscar(string? q)
    {
        q = (q ?? "").Trim();
        if (q == "") return Json(Array.Empty<object>());
        var lista = await db.Variantes.AsNoTracking().Include(v => v.Producto)
            .Where(v => v.Activa && v.Producto!.Activo && (v.Codigo == q || EF.Functions.Collate(v.Producto.Nombre, "Latin1_General_CI_AI").Contains(q) || v.Referencia == q))
            .OrderByDescending(v => v.Codigo == q).ThenBy(v => v.Producto!.Nombre).ThenBy(v => v.Id).Take(8).ToListAsync();
        var d = await inventario.DisponiblesAsync(lista);
        var ids = lista.Where(v => v.Producto!.UsaSerial).Select(v => v.Id).ToList();
        var seriales = await db.Seriales.Where(s => ids.Contains(s.VarianteId) && s.Estado == EstadoSerial.Disponible).OrderBy(s => s.Serial).Select(s => new { s.VarianteId, s.Serial }).ToListAsync();
        return Json(lista.Select(v => new
        {
            v.Id, Nombre = v.NombreCompleto, v.Codigo, v.Precio, v.Producto!.Medida, v.Producto.Paso, Disponible = d[v.Id],
            Seriales = v.Producto.UsaSerial ? seriales.Where(s => s.VarianteId == v.Id).Select(s => s.Serial).ToList() : null
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Cobrar([FromBody] Cobro cobro)
    {
        if (!ModelState.IsValid || cobro.Items == null || cobro.Pagos == null) throw new ReglaException("Revisa los datos de la venta.");
        var v = await ventas.CobrarAsync(cobro, UsuarioId, Rol);
        return Json(new { url = Url.Action("Detalle", "Ventas", new { area = "Panel", negocio = Actual.Negocio!.Enlace, id = v.Id, nueva = true }) });
    }

    [HttpPost]
    public async Task<IActionResult> Mover(bool retiro, decimal valor, string motivo)
    {
        await caja.MoverAsync(UsuarioId, retiro, valor, motivo);
        Avisar(retiro ? "Retiro registrado." : "Ingreso registrado.");
        return Ir("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Cerrar() => await caja.AbiertoAsync(UsuarioId) == null ? Ir("Index") : View(((decimal?)null, (decimal?)null));

    [HttpPost]
    public async Task<IActionResult> Cerrar(decimal contado, string? motivo)
    {
        var (cerrado, diferencia, id) = await caja.CerrarAsync(UsuarioId, contado, motivo);
        if (!cerrado) return View(((decimal?)contado, (decimal?)diferencia));
        Avisar("Turno cerrado.");
        return Ir("Turno", id: id);
    }

    [Solo(Rol.Dueno)]
    public async Task<IActionResult> Turnos() => View(await db.Turnos.AsNoTracking().Include(t => t.Usuario).OrderByDescending(t => t.Id).Take(100).ToListAsync());

    public async Task<IActionResult> Turno(int id)
    {
        var t = await db.Turnos.AsNoTracking().Include(x => x.Usuario).FirstOrDefaultAsync(x => x.Id == id);
        // Un cajero no ve lo esperado de un turno que sigue abierto
        if (t == null || !EsDueno && (t.UsuarioId != UsuarioId || t.CerradoEn == null)) return NotFound();
        ViewBag.Movimientos = await db.MovimientosCaja.AsNoTracking().Where(m => m.TurnoId == id).OrderBy(m => m.Id).ToListAsync();
        ViewBag.Ventas = await db.Ventas.CountAsync(v => v.TurnoId == id && !v.Anulada);
        return View((t, await caja.ResumenAsync(t)));
    }
}
