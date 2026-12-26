using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Areas.Panel.Controllers;

public class VarianteForm
{
    public int Id { get; set; }
    [StringLength(40)] public string Valor1 { get; set; } = "";
    [StringLength(40)] public string Valor2 { get; set; } = "";
    public decimal Precio { get; set; }
    [StringLength(60)] public string Codigo { get; set; } = "";
    [StringLength(60)] public string Referencia { get; set; } = "";
    public decimal StockMinimo { get; set; }
    public bool Activa { get; set; } = true;
}

public class ProductoForm
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(100, ErrorMessage = "Usa máximo 100 caracteres.")] public string Nombre { get; set; } = "";
    [StringLength(1000)] public string Descripcion { get; set; } = "";
    public int CategoriaId { get; set; }
    [StringLength(60)] public string NuevaCategoria { get; set; } = "";
    public Impuesto Impuesto { get; set; }
    public string Medida { get; set; } = "";
    public decimal Paso { get; set; } = 1;
    public bool UsaLotes { get; set; }
    public bool UsaSerial { get; set; }
    [Range(0, 120, ErrorMessage = "La garantía va de 0 a 120 meses.")] public int GarantiaMeses { get; set; }
    [StringLength(30)] public string Opcion1 { get; set; } = "";
    [StringLength(30)] public string Opcion2 { get; set; } = "";
    public bool Activo { get; set; } = true;
    public IFormFile? Imagen { get; set; }
    public string? ImagenUrl { get; set; }
    public List<VarianteForm> Variantes { get; set; } = [];
}

[Solo(Rol.Dueno)]
public class ProductosController(TiendaContext db, IImagenes imagenes, NegocioService negocios) : PanelController
{
    public async Task<IActionResult> Index(string? q) => View(await db.Productos.AsNoTracking().Include(p => p.Categoria).Include(p => p.Variantes)
        .Where(p => string.IsNullOrEmpty(q) || EF.Functions.Collate(p.Nombre, "Latin1_General_CI_AI").Contains(q)).OrderBy(p => p.Nombre).Take(500).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var f = new ProductoForm();
        if (id != 0)
        {
            var p = await db.Productos.AsNoTracking().Include(x => x.Variantes).FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return NotFound();
            f = new()
            {
                Id = p.Id, Nombre = p.Nombre, Descripcion = p.Descripcion, CategoriaId = p.CategoriaId, Impuesto = p.Impuesto, Medida = p.Medida, Paso = p.Paso,
                UsaLotes = p.UsaLotes, UsaSerial = p.UsaSerial, GarantiaMeses = p.GarantiaMeses, Opcion1 = p.Opcion1, Opcion2 = p.Opcion2, Activo = p.Activo, ImagenUrl = p.ImagenUrl,
                Variantes = p.Variantes.OrderBy(v => v.Id).Select(v => new VarianteForm { Id = v.Id, Valor1 = v.Valor1, Valor2 = v.Valor2, Precio = v.Precio, Codigo = v.Codigo ?? "", Referencia = v.Referencia, StockMinimo = v.StockMinimo, Activa = v.Activa }).ToList()
            };
        }
        return await FormularioAsync(f);
    }

    [HttpPost, RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Editar(int id, ProductoForm f)
    {
        f.Id = id;
        // La primera fila siempre cuenta; las demás solo si tienen algo escrito
        f.Variantes = f.Variantes.Where((v, i) => i == 0 || v.Id != 0 || v.Precio != 0 || v.Valor1 + v.Valor2 + v.Codigo != "").ToList();
        if (!ModelState.IsValid) return await FormularioAsync(f);
        try
        {
            var nuevo = await GuardarAsync(f);
            Avisar("Producto guardado.");
            // Un producto nuevo no tiene existencias: el siguiente paso natural es registrarlas
            return id == 0 ? RedirectToAction("Mover", "Inventario", new { area = "Panel", negocio = Actual.Negocio!.Enlace, variante = nuevo.Variantes[0].Id }) : Ir("Index");
        }
        catch (ReglaException e) { ModelState.AddModelError("", e.Message); return await FormularioAsync(f); }
    }

    private async Task<Producto> GuardarAsync(ProductoForm f)
    {
        var n = Actual.Negocio!;
        var p = f.Id == 0 ? new Producto() : await db.Productos.Include(x => x.Variantes).FirstOrDefaultAsync(x => x.Id == f.Id) ?? throw new ReglaException("Ese producto ya no existe.");
        // Solo se aceptan funciones activas, salvo que el producto ya las usara
        if (!n.UsaMedida && p.Medida == "") f.Medida = "";
        if (!n.UsaVencimientos && !p.UsaLotes) f.UsaLotes = false;
        if (!n.UsaSeriales && !p.UsaSerial) f.UsaSerial = false;
        if (!n.UsaVariantes && p.Opcion1 == "") { f.Opcion1 = f.Opcion2 = ""; f.Variantes = f.Variantes.Take(1).ToList(); }

        if (f.Medida is not ("" or "kg" or "L" or "m")) throw new ReglaException("Elige una unidad de la lista.");
        if (f.Medida == "") f.Paso = 1;
        else if (f.Paso is < 0.001m or > 100 || f.Paso != Math.Round(f.Paso, 3)) throw new ReglaException("El paso debe estar entre 0.001 y 100.");
        if (f.UsaLotes && f.UsaSerial) throw new ReglaException("Un producto no puede usar vencimientos y seriales a la vez.");
        if (f.UsaSerial && f.Medida != "") throw new ReglaException("Los productos con serial se venden por unidad.");
        if (!Enum.IsDefined(f.Impuesto)) throw new ReglaException("Elige un impuesto de la lista.");
        if (f.Variantes.Count == 0) throw new ReglaException("Escribe el precio.");
        if (f.Variantes.Count > 1 && f.Opcion1 == "") throw new ReglaException("Escribe qué cambia entre las variantes, por ejemplo Talla.");
        if (f.Opcion1 != "" && f.Variantes.Any(v => v.Valor1.Trim() == "")) throw new ReglaException($"Completa {f.Opcion1} en cada variante.");
        if (f.Variantes.Any(v => v.Precio <= 0 || v.Precio > 1_000_000_000 || v.Precio != Math.Floor(v.Precio))) throw new ReglaException("Cada precio debe ser un valor en pesos enteros mayor que cero.");
        if (f.Variantes.Any(v => v.StockMinimo < 0)) throw new ReglaException("El stock mínimo no puede ser negativo.");
        if (f.Variantes.GroupBy(v => (v.Valor1.Trim().ToLowerInvariant(), v.Valor2.Trim().ToLowerInvariant())).Any(g => g.Count() > 1)) throw new ReglaException("Hay dos variantes iguales.");
        if (f.Id != 0 && (p.Medida != f.Medida || p.UsaLotes != f.UsaLotes || p.UsaSerial != f.UsaSerial)
            && (await db.Movimientos.AnyAsync(m => m.Variante!.ProductoId == p.Id) || await db.PedidoLineas.AnyAsync(l => l.Variante!.ProductoId == p.Id)))
            throw new ReglaException("Este producto ya tiene historial: no puedes cambiar la unidad, los vencimientos ni los seriales. Crea otro producto.");

        if (f.NuevaCategoria.Trim() is { Length: > 0 } nombre)
            p.Categoria = await db.Categorias.FirstOrDefaultAsync(c => c.Nombre == nombre) ?? new Categoria { Nombre = nombre };
        else
            p.Categoria = await db.Categorias.FirstOrDefaultAsync(c => c.Id == f.CategoriaId) ?? throw new ReglaException("Elige una categoría.");

        (p.Nombre, p.Descripcion, p.Impuesto, p.Medida, p.Paso) = (f.Nombre.Trim(), f.Descripcion.Trim(), f.Impuesto, f.Medida, f.Paso);
        (p.UsaLotes, p.UsaSerial, p.GarantiaMeses, p.Activo) = (f.UsaLotes, f.UsaSerial, f.GarantiaMeses, f.Activo);
        (p.Opcion1, p.Opcion2) = (f.Opcion1.Trim(), f.Opcion1.Trim() == "" ? "" : f.Opcion2.Trim());
        if (f.Id == 0) db.Productos.Add(p);

        foreach (var x in f.Variantes)
        {
            var v = x.Id == 0 ? null : p.Variantes.FirstOrDefault(v => v.Id == x.Id) ?? throw new ReglaException("Una variante ya no existe.");
            if (v == null) p.Variantes.Add(v = new Variante());
            else if (v.Precio != x.Precio) negocios.Anotar(UsuarioId, "Cambió un precio", $"{p.Nombre} {v.Valores}: de {Formato.Pesos(v.Precio)} a {Formato.Pesos(x.Precio)}");
            (v.Valor1, v.Valor2) = p.Opcion1 == "" ? ("", "") : (x.Valor1.Trim(), p.Opcion2 == "" ? "" : x.Valor2.Trim());
            (v.Precio, v.Referencia, v.StockMinimo, v.Activa) = (x.Precio, x.Referencia.Trim(), x.StockMinimo, x.Activa || f.Variantes.Count == 1);
            v.Codigo = x.Codigo.Trim() is { Length: > 0 } codigo ? codigo : null;
            if (v.Codigo != null && (f.Variantes.Count(o => o.Codigo.Trim() == v.Codigo) > 1 || await db.Variantes.AnyAsync(o => o.Codigo == v.Codigo && o.Id != x.Id)))
                throw new ReglaException($"El código {v.Codigo} ya lo usa otro producto.");
        }

        var anterior = p.ImagenUrl;
        if (f.Imagen != null)
        {
            if (n.EsDemo) throw new ReglaException("En la demostración no se suben imágenes.");
            p.ImagenUrl = await imagenes.GuardarAsync(f.Imagen);
        }
        await db.SaveChangesAsync();
        if (p.ImagenUrl != anterior) imagenes.Borrar(anterior);
        return p;
    }

    private async Task<IActionResult> FormularioAsync(ProductoForm f)
    {
        if (f.Variantes.Count == 0) f.Variantes.Add(new VarianteForm());
        ViewBag.Categorias = await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync();
        return View("Editar", f);
    }

    public async Task<IActionResult> Categorias() =>
        View(await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).Select(c => new ValueTuple<Categoria, int>(c, db.Productos.Count(p => p.CategoriaId == c.Id))).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Categoria(int id, string nombre)
    {
        nombre = nombre.Trim();
        if (nombre.Length is 0 or > 60) throw new ReglaException("Escribe un nombre de hasta 60 caracteres.");
        if (await db.Categorias.AnyAsync(c => c.Nombre == nombre && c.Id != id)) throw new ReglaException("Ya existe esa categoría.");
        if (id == 0) db.Categorias.Add(new Categoria { Nombre = nombre });
        else (await db.Categorias.FirstOrDefaultAsync(c => c.Id == id) ?? throw new ReglaException("Esa categoría ya no existe.")).Nombre = nombre;
        await db.SaveChangesAsync();
        Avisar("Categoría guardada.");
        return Ir("Categorias");
    }

    [HttpPost]
    public async Task<IActionResult> BorrarCategoria(int id)
    {
        if (await db.Productos.AnyAsync(p => p.CategoriaId == id)) throw new ReglaException("Esta categoría tiene productos. Muévelos antes de borrarla.");
        await db.Categorias.Where(c => c.Id == id).ExecuteDeleteAsync();
        Avisar("Categoría borrada.");
        return Ir("Categorias");
    }
}
