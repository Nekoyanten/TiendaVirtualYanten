using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Controllers;

public record LineaCarrito(Variante Variante, decimal Cantidad, decimal Disponible)
{
    public decimal Total => Dinero.APeso(Variante.Precio * Cantidad);
}

public record TiendaVista(List<Producto> Productos, List<Categoria> Categorias, string Q, int? Cat, int Pagina, bool HayMas,
    Dictionary<int, decimal> Carrito, Dictionary<int, decimal> Disponibles, decimal Total, bool PuedeRepetir);

public class DatosForm
{
    public Guid Clave { get; set; } = Guid.NewGuid();
    [Required(ErrorMessage = "Escribe tu nombre."), StringLength(100)] public string Nombre { get; set; } = "";
    [Required(ErrorMessage = "Escribe tu celular."), RegularExpression(@"^3\d{9}$", ErrorMessage = "El celular tiene 10 dígitos y empieza por 3.")] public string Celular { get; set; } = "";
    [EmailAddress(ErrorMessage = "Escribe un correo válido.")] public string? Correo { get; set; }
    public bool Domicilio { get; set; }
    [StringLength(200)] public string Direccion { get; set; } = "";
    public MedioPago Medio { get; set; }
    [StringLength(300)] public string Nota { get; set; } = "";
    public string TipoDocumento { get; set; } = "CC";
    [StringLength(20)] public string Documento { get; set; } = "";
    [Range(typeof(bool), "true", "true", ErrorMessage = "Autoriza el uso de tus datos para hacer el pedido.")] public bool Autoriza { get; set; }
    public decimal SubtotalVisto { get; set; }
}

[Route("/{negocio}")]
public class TiendaController(TiendaContext db, NegocioActual actual, Carrito carrito, InventarioService inventario, PedidoService pedidos) : ControladorBase
{
    private const int PorPagina = 48;
    private Negocio N => actual.Negocio!;

    public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext c)
    {
        // Los pedidos y comprobantes ya creados siguen visibles aunque la tienda cierre
        var consulta = c.ActionDescriptor.RouteValues["action"] is "Pedido" or "Comprobante" or "Estilo";
        if (!consulta && (!N.Publicado || N.Suspendido)) c.Result = View("Cerrada");
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, int? cat, int pagina = 1)
    {
        q = (q ?? "").Trim();
        pagina = Math.Clamp(pagina, 1, 100);
        var desde = DateTime.UtcNow.AddDays(-30);
        var consulta = db.Productos.AsNoTracking().Where(p => p.Activo && p.Variantes.Any(v => v.Activa));
        if (q != "") consulta = consulta.Where(p => EF.Functions.Collate(p.Nombre, "Latin1_General_CI_AI").Contains(q));
        if (cat != null) consulta = consulta.Where(p => p.CategoriaId == cat);
        // Primero lo más vendido del último mes
        var lista = await consulta
            .OrderByDescending(p => db.VentaLineas.Where(l => l.Variante!.ProductoId == p.Id && l.Venta!.Fecha > desde).Sum(l => (decimal?)l.Total) ?? 0)
            .ThenBy(p => p.Nombre).Include(p => p.Variantes.Where(v => v.Activa).OrderBy(v => v.Id)).Take(PorPagina * pagina + 1).AsSplitQuery().ToListAsync();
        var lineas = await LineasAsync();
        var categorias = await db.Categorias.AsNoTracking().Where(c => db.Productos.Any(p => p.CategoriaId == c.Id && p.Activo)).OrderBy(c => c.Nombre).ToListAsync();
        var repetir = lineas.Count == 0 && UsuarioIdOpcional is { } u && await db.Pedidos.AnyAsync(p => p.UsuarioId == u);
        return View(new TiendaVista(lista.Take(PorPagina * pagina).ToList(), categorias, q, cat, pagina, lista.Count > PorPagina * pagina,
            lineas.ToDictionary(l => l.Variante.Id, l => l.Cantidad), await inventario.DisponiblesAsync(lista.SelectMany(p => p.Variantes).ToList()),
            lineas.Sum(l => l.Total), repetir));
    }

    /// <summary>Los colores de esta tienda. La dirección lleva la versión, así que se puede guardar en caché sin límite.</summary>
    [HttpGet("estilo.css")]
    public IActionResult Estilo()
    {
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return Content(Apariencia.Calcular(N).Css, "text/css; charset=utf-8");
    }

    [HttpGet("p/{id:int}")]
    public async Task<IActionResult> Detalle(int id)
    {
        var p = await db.Productos.AsNoTracking().Include(x => x.Categoria).Include(x => x.Variantes.Where(v => v.Activa).OrderBy(v => v.Id)).FirstOrDefaultAsync(x => x.Id == id && x.Activo);
        if (p == null) return NotFound();
        var lineas = await LineasAsync();
        return View(new TiendaVista([p], [], "", null, 1, false, lineas.ToDictionary(l => l.Variante.Id, l => l.Cantidad),
            await inventario.DisponiblesAsync(p.Variantes), lineas.Sum(l => l.Total), false));
    }

    /// <summary>Suma o resta un paso. Limita al stock para que la persona se entere antes de confirmar.</summary>
    [HttpPost("carrito")]
    public async Task<IActionResult> Cambiar(int id, int signo, string? volver)
    {
        var c = carrito.Leer();
        var v = await inventario.BuscarAsync(id);
        var nueva = c.GetValueOrDefault(id) + Math.Sign(signo) * v.Producto!.Paso;
        if (signo > 0)
        {
            var disponible = (await inventario.DisponiblesAsync([v]))[id];
            if (!v.Activa || !v.Producto.Activo || nueva > disponible)
                TempData["Error"] = $"Solo quedan {Formato.Cantidad(disponible, v.Producto.Medida)} de {v.NombreCompleto}.";
            else if (c.Count >= PedidoService.MaximoLineas && !c.ContainsKey(id)) TempData["Error"] = "Tu pedido ya tiene el máximo de productos.";
            else c[id] = nueva;
        }
        else if (nueva <= 0) c.Remove(id);
        else c[id] = nueva;
        carrito.Guardar(c);
        return Url.IsLocalUrl(volver) ? LocalRedirect(volver) : RedirectToAction("Index", new { negocio = N.Enlace });
    }

    [HttpGet("datos")]
    public async Task<IActionResult> Datos()
    {
        var lineas = await LineasAsync();
        if (lineas.Count == 0) return RedirectToAction("Index", new { negocio = N.Enlace });
        var f = new DatosForm { Domicilio = !N.AceptaRecoger, Medio = N.AceptaEfectivo ? MedioPago.Efectivo : N.AceptaTransferencia ? MedioPago.Transferencia : MedioPago.Tarjeta };
        if (UsuarioIdOpcional is { } u && await db.Clientes.AsNoTracking().Where(c => c.UsuarioId == u).OrderByDescending(c => c.Id).FirstOrDefaultAsync() is { } c)
            (f.Nombre, f.Celular, f.Correo, f.Direccion) = (c.Nombre, c.Celular, c.Correo, c.Direccion);
        ViewBag.Lineas = lineas;
        return View(f);
    }

    [HttpPost("datos"), EnableRateLimiting("sensible")]
    public async Task<IActionResult> Datos(DatosForm f)
    {
        var lineas = await LineasAsync();
        // Si el primer envío ya entró, el carrito está vacío: se muestra ese pedido
        if (lineas.Count == 0)
            return await db.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.Clave == f.Clave) is { } previo
                ? RedirectToAction("Pedido", new { negocio = N.Enlace, codigo = previo.Codigo }) : RedirectToAction("Index", new { negocio = N.Enlace });
        if (ModelState.IsValid)
            try
            {
                var p = await pedidos.CrearAsync(new(f.Clave, f.Nombre, f.Celular, f.Correo ?? "", f.Domicilio, f.Direccion, f.Medio, f.Nota,
                    f.SubtotalVisto + (f.Domicilio ? N.TarifaDomicilio : 0), f.TipoDocumento, f.Documento), carrito.Leer(), UsuarioIdOpcional);
                carrito.Guardar([]);
                return RedirectToAction("Pedido", new { negocio = N.Enlace, codigo = p.Codigo });
            }
            catch (ReglaException e) { ModelState.AddModelError("", e.Message); }
        // Sin esto, el formulario repetiría el subtotal viejo
        ModelState.Remove(nameof(f.SubtotalVisto));
        ViewBag.Lineas = lineas;
        return View(f);
    }

    [HttpGet("pedido/{codigo}")]
    public async Task<IActionResult> Pedido(string codigo)
    {
        var p = await db.Pedidos.AsNoTracking().Include(x => x.Lineas).FirstOrDefaultAsync(x => x.Codigo == codigo);
        if (p == null) return NotFound();
        ViewBag.Venta = await db.Ventas.Where(v => v.PedidoId == p.Id).Select(v => v.Codigo).FirstOrDefaultAsync();
        return View(p);
    }

    [HttpGet("mis-pedidos"), Authorize]
    public async Task<IActionResult> MisPedidos() =>
        View(await db.Pedidos.AsNoTracking().Include(p => p.Lineas).Where(p => p.UsuarioId == UsuarioId).OrderByDescending(p => p.Id).Take(50).ToListAsync());

    [HttpPost("repetir"), Authorize]
    public async Task<IActionResult> Repetir(int? id)
    {
        var p = await db.Pedidos.AsNoTracking().Include(x => x.Lineas).ThenInclude(l => l.Variante!.Producto)
            .Where(x => x.UsuarioId == UsuarioId && (id == null || x.Id == id)).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if (p == null) return NotFound();
        var vivas = p.Lineas.Where(l => l.Variante!.Activa && l.Variante.Producto!.Activo).ToList();
        var disponibles = await inventario.DisponiblesAsync(vivas.Select(l => l.Variante!).ToList());
        var c = new Dictionary<int, decimal>();
        foreach (var l in vivas)
        {
            var paso = l.Variante!.Producto!.Paso;
            var q = Math.Floor(Math.Min(l.Cantidad, disponibles[l.VarianteId]) / paso) * paso;
            if (q > 0) c[l.VarianteId] = q;
        }
        carrito.Guardar(c);
        if (c.Count < p.Lineas.Count || p.Lineas.Any(l => c.GetValueOrDefault(l.VarianteId) < l.Cantidad))
            TempData["Error"] = "Algunos productos ya no están disponibles en la misma cantidad.";
        return RedirectToAction("Index", new { negocio = N.Enlace });
    }

    [HttpGet("comprobante/{codigo}")]
    public async Task<IActionResult> Comprobante(string codigo)
    {
        var v = await db.Ventas.AsNoTracking().Include(x => x.Lineas).ThenInclude(l => l.Seriales).Include(x => x.Pagos).Include(x => x.Usuario)
            .Include(x => x.Cliente).AsSplitQuery().FirstOrDefaultAsync(x => x.Codigo == codigo);
        return v == null ? NotFound() : View(v);
    }

    /// <summary>El carrito con precios y stock de ahora. Lo que ya no se vende desaparece.</summary>
    private async Task<List<LineaCarrito>> LineasAsync()
    {
        var c = carrito.Leer();
        if (c.Count == 0) return [];
        var ids = c.Keys.ToList();
        var vs = await db.Variantes.AsNoTracking().Include(v => v.Producto).Where(v => ids.Contains(v.Id) && v.Activa && v.Producto!.Activo).ToListAsync();
        if (vs.Count < c.Count) carrito.Guardar(c.Where(x => vs.Any(v => v.Id == x.Key)).ToDictionary());
        var d = await inventario.DisponiblesAsync(vs);
        return vs.Select(v => new LineaCarrito(v, c[v.Id], d[v.Id])).ToList();
    }
}
