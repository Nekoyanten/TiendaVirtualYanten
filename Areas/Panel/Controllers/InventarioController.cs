using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Areas.Panel.Controllers;

public record InventarioVista(List<Variante> Variantes, Dictionary<int, DateOnly> Vence, Dictionary<int, int> Seriales, string Filtro, string Q, List<Movimiento> Ultimos);

public class MovimientoForm
{
    public int VarianteId { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public decimal Cantidad { get; set; }
    public decimal Costo { get; set; }
    public string Motivo { get; set; } = "";
    public int? ProveedorId { get; set; }
    public string Lote { get; set; } = "";
    public DateOnly? Vence { get; set; }
    public int? LoteId { get; set; }
    public string Seriales { get; set; } = "";
}

[Solo(Rol.Dueno, Rol.Bodega)]
public class InventarioController(TiendaContext db, InventarioService inventario) : PanelController
{
    public async Task<IActionResult> Index(string filtro = "todos", string? q = null)
    {
        q = (q ?? "").Trim();
        var pronto = Formato.Hoy.AddDays(15);
        var consulta = db.Variantes.AsNoTracking().Include(v => v.Producto).Where(v => v.Activa && v.Producto!.Activo);
        if (q != "") consulta = consulta.Where(v => EF.Functions.Collate(v.Producto!.Nombre, "Latin1_General_CI_AI").Contains(q) || v.Codigo == q);
        consulta = filtro switch
        {
            "bajo" => consulta.Where(v => v.Existencias - v.Reservado <= v.StockMinimo),
            "vence" => consulta.Where(v => db.Lotes.Any(l => l.VarianteId == v.Id && l.Cantidad > 0 && l.Vence <= pronto)),
            _ => consulta
        };
        var lista = await consulta.OrderBy(v => v.Producto!.Nombre).ThenBy(v => v.Id).Take(1000).ToListAsync();
        var vence = await db.Lotes.Where(l => l.Cantidad > 0).GroupBy(l => l.VarianteId).Select(g => new { g.Key, F = g.Min(l => l.Vence) }).ToDictionaryAsync(x => x.Key, x => x.F);
        var seriales = await db.Seriales.Where(s => s.Estado == EstadoSerial.Disponible).GroupBy(s => s.VarianteId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        return View(new InventarioVista(lista, vence, seriales, filtro, q, await MovimientosAsync(null, 8)));
    }

    public async Task<IActionResult> Movimientos(int? variante)
    {
        ViewBag.Variante = variante == null ? null : await db.Variantes.AsNoTracking().Include(v => v.Producto).FirstOrDefaultAsync(v => v.Id == variante);
        return View(await MovimientosAsync(variante, 200));
    }

    private Task<List<Movimiento>> MovimientosAsync(int? variante, int cuantos) =>
        db.Movimientos.AsNoTracking().Include(m => m.Variante!.Producto).Include(m => m.Usuario).Include(m => m.Proveedor).Include(m => m.Lote)
            .Where(m => variante == null || m.VarianteId == variante).OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id).Take(cuantos).ToListAsync();

    [HttpGet]
    public Task<IActionResult> Mover(int variante) => FormularioAsync(new MovimientoForm { VarianteId = variante });

    [HttpPost]
    public async Task<IActionResult> Mover(MovimientoForm f)
    {
        if (ModelState.IsValid)
            try
            {
                if (f.Tipo == TipoMovimiento.Entrada && f.ProveedorId != null && !await db.Proveedores.AnyAsync(p => p.Id == f.ProveedorId)) throw new ReglaException("Elige un proveedor de la lista.");
                await inventario.RegistrarAsync(new(f.VarianteId, f.Tipo, f.Cantidad, f.Costo, f.Motivo, f.Tipo == TipoMovimiento.Entrada ? f.ProveedorId : null,
                    f.Lote, f.Vence, f.LoteId, [.. f.Seriales.Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)]), UsuarioId);
                Avisar("Movimiento guardado.");
                return Ir("Index");
            }
            catch (ReglaException e) { ModelState.AddModelError("", e.Message); }
        return await FormularioAsync(f);
    }

    private async Task<IActionResult> FormularioAsync(MovimientoForm f)
    {
        ViewBag.Variantes = await db.Variantes.AsNoTracking().Include(v => v.Producto).Where(v => v.Activa).OrderBy(v => v.Producto!.Nombre).ThenBy(v => v.Id).ToListAsync();
        ViewBag.Lotes = await db.Lotes.AsNoTracking().Where(l => l.Cantidad > 0).OrderBy(l => l.Vence).ToListAsync();
        ViewBag.Proveedores = await db.Proveedores.AsNoTracking().OrderBy(p => p.Nombre).ToListAsync();
        return View("Mover", f);
    }

    public async Task<IActionResult> Proveedores() => View(await db.Proveedores.AsNoTracking().OrderBy(p => p.Nombre).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Proveedor(int id, string nombre, string? documento, string? telefono)
    {
        if (nombre.Trim().Length is 0 or > 100) throw new ReglaException("Escribe el nombre del proveedor.");
        var p = id == 0 ? new Proveedor() : await db.Proveedores.FirstOrDefaultAsync(x => x.Id == id) ?? throw new ReglaException("Ese proveedor ya no existe.");
        (p.Nombre, p.Documento, p.Telefono) = (nombre.Trim(), (documento ?? "").Trim(), (telefono ?? "").Trim());
        if (id == 0) db.Proveedores.Add(p);
        await db.SaveChangesAsync();
        Avisar("Proveedor guardado.");
        return Ir("Proveedores");
    }
}
