using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Areas.Panel.Controllers;

public class AjustesForm
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(60)] public string Nombre { get; set; } = "";
    [StringLength(120)] public string Lema { get; set; } = "";
    [StringLength(120)] public string Horario { get; set; } = "";
    [RegularExpression(@"^(3\d{9})?$", ErrorMessage = "El WhatsApp tiene 10 dígitos y empieza por 3.")] public string WhatsApp { get; set; } = "";
    public bool UsaVariantes { get; set; }
    public bool UsaCodigos { get; set; }
    public bool UsaMedida { get; set; }
    public bool UsaVencimientos { get; set; }
    public bool UsaSeriales { get; set; }
    public bool UsaGarantia { get; set; }
    public bool AceptaRecoger { get; set; }
    public bool AceptaDomicilio { get; set; }
    [Range(0, 1000000, ErrorMessage = "Revisa la tarifa.")] public decimal TarifaDomicilio { get; set; }
    [Range(0, 10000000, ErrorMessage = "Revisa el pedido mínimo.")] public decimal PedidoMinimo { get; set; }
    public bool AceptaEfectivo { get; set; }
    public bool AceptaTarjeta { get; set; }
    public bool AceptaTransferencia { get; set; }
    [StringLength(300)] public string DatosTransferencia { get; set; } = "";
    [Range(2, 72, ErrorMessage = "Elige entre 2 y 72 horas.")] public int HorasVencePedido { get; set; }
    [Range(0, 100, ErrorMessage = "El descuento va de 0 a 100.")] public decimal DescuentoMaxCajero { get; set; }
    public bool PersonaJuridica { get; set; }
    public string TipoDocumento { get; set; } = "CC";
    [RegularExpression(@"^[A-Za-z0-9]*$", ErrorMessage = "Escribe el documento sin puntos ni guiones."), StringLength(15)] public string Documento { get; set; } = "";
    [StringLength(150)] public string RazonSocial { get; set; } = "";
    public bool ResponsableIva { get; set; }
    [StringLength(200)] public string Direccion { get; set; } = "";
    [StringLength(80)] public string Municipio { get; set; } = "";
    [EmailAddress(ErrorMessage = "Escribe un correo válido.")] public string? Correo { get; set; }
    [StringLength(20)] public string Telefono { get; set; } = "";
}

public class AparienciaForm
{
    public string Fondo { get; set; } = "oscuro";
    public string? ColorFondo { get; set; }
    public string Acento { get; set; } = "turquesa";
    public string? ColorAcento { get; set; }
    public string Fuente { get; set; } = "clasica";
    public string Esquinas { get; set; } = "suaves";
    public string Vista { get; set; } = "lista";
    [StringLength(140, ErrorMessage = "El anuncio tiene máximo 140 caracteres.")] public string Anuncio { get; set; } = "";
    [RegularExpression(@"^@?[A-Za-z0-9._]{0,30}$", ErrorMessage = "Escribe solo el usuario de Instagram, sin el enlace.")] public string Instagram { get; set; } = "";
    [RegularExpression(@"^@?[A-Za-z0-9.\-]{0,50}$", ErrorMessage = "Escribe solo el nombre de la página de Facebook, sin el enlace.")] public string Facebook { get; set; } = "";
    public IFormFile? Logo { get; set; }
    public bool QuitarLogo { get; set; }
    public IFormFile? Portada { get; set; }
    public bool QuitarPortada { get; set; }
}

[Solo(Rol.Dueno)]
public class AjustesController(TiendaContext db, NegocioService negocios, IImagenes imagenes) : PanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var f = new AjustesForm();
        Copiar(Actual.Negocio!, f);
        ViewBag.Pendientes = await negocios.PendientesAsync();
        return View(f);
    }

    [HttpPost]
    public async Task<IActionResult> Index(AjustesForm f)
    {
        var n = Actual.Negocio!;
        if (f.TarifaDomicilio != Math.Floor(f.TarifaDomicilio) || f.PedidoMinimo != Math.Floor(f.PedidoMinimo)) ModelState.AddModelError("", "Usa pesos enteros.");
        if (!Documentos.Tipos.Any(t => t.Codigo == f.TipoDocumento)) ModelState.AddModelError(nameof(f.TipoDocumento), "Elige el tipo de documento.");
        if (f.TipoDocumento == "NIT" && f.Documento != "" && Documentos.DigitoVerificacion(f.Documento) == null) ModelState.AddModelError(nameof(f.Documento), "Escribe el NIT solo con números, sin dígito de verificación.");
        if (f.AceptaTransferencia && f.DatosTransferencia.Trim() == "") ModelState.AddModelError(nameof(f.DatosTransferencia), "Escribe a dónde transferir.");
        if (n.Publicado && (!f.AceptaRecoger && !f.AceptaDomicilio || !f.AceptaEfectivo && !f.AceptaTarjeta && !f.AceptaTransferencia))
            ModelState.AddModelError("", "Una tienda publicada necesita una forma de entrega y un medio de pago.");
        await RevisarFuncionAsync(n.UsaVariantes && !f.UsaVariantes, p => p.Opcion1 != "", "variantes");
        await RevisarFuncionAsync(n.UsaCodigos && !f.UsaCodigos, p => p.Variantes.Any(v => v.Codigo != null), "códigos de barras");
        await RevisarFuncionAsync(n.UsaMedida && !f.UsaMedida, p => p.Medida != "", "venta por medida");
        await RevisarFuncionAsync(n.UsaVencimientos && !f.UsaVencimientos, p => p.UsaLotes, "vencimientos");
        await RevisarFuncionAsync(n.UsaSeriales && !f.UsaSeriales, p => p.UsaSerial, "seriales");
        await RevisarFuncionAsync(n.UsaGarantia && !f.UsaGarantia, p => p.GarantiaMeses > 0, "garantía");
        ViewBag.Pendientes = await negocios.PendientesAsync();
        if (!ModelState.IsValid) return View(f);

        f.Correo ??= "";
        Copiar(f, n);
        negocios.Anotar(UsuarioId, "Cambió los ajustes", "");
        await db.SaveChangesAsync();
        Avisar("Ajustes guardados.");
        return Ir("Index");
    }

    [HttpGet]
    public IActionResult Apariencia()
    {
        var n = Actual.Negocio!;
        return View(new AparienciaForm
        {
            Fondo = n.ColorFondo != null ? "propio" : n.TemaClaro ? "claro" : "oscuro", ColorFondo = n.ColorFondo,
            Acento = n.Acento, ColorAcento = n.ColorAcento,
            Fuente = n.Fuente, Esquinas = n.Esquinas, Vista = n.Vista, Anuncio = n.Anuncio, Instagram = n.Instagram, Facebook = n.Facebook,
        });
    }

    [HttpPost, RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Apariencia(AparienciaForm f)
    {
        var n = Actual.Negocio!;
        var estilo = Services.Apariencia.Calcular(f.Fondo, f.ColorFondo, f.Acento, f.ColorAcento);
        foreach (var p in estilo.Problemas) ModelState.AddModelError("", p);
        if (!Services.Apariencia.Valido(f.Fuente, Services.Apariencia.Fuentes)) ModelState.AddModelError(nameof(f.Fuente), "Elige un tipo de letra de la lista.");
        if (!Services.Apariencia.Valido(f.Esquinas, Services.Apariencia.Esquinas)) ModelState.AddModelError(nameof(f.Esquinas), "Elige una forma de esquinas de la lista.");
        if (!Services.Apariencia.Valido(f.Vista, Services.Apariencia.Vistas)) ModelState.AddModelError(nameof(f.Vista), "Elige cómo mostrar los productos.");
        if (n.EsDemo && (f.Logo != null || f.Portada != null)) ModelState.AddModelError("", "En la demostración no se suben imágenes.");
        if (!ModelState.IsValid) return View(f);

        var (logo, portada) = (n.LogoUrl, n.PortadaUrl);
        if (f.Logo != null) n.LogoUrl = await imagenes.GuardarAsync(f.Logo);
        else if (f.QuitarLogo) n.LogoUrl = null;
        if (f.Portada != null) n.PortadaUrl = await imagenes.GuardarAsync(f.Portada, 1600);
        else if (f.QuitarPortada) n.PortadaUrl = null;

        n.Acento = f.Acento;
        n.ColorAcento = f.Acento == "propio" ? f.ColorAcento!.ToLowerInvariant() : null;
        n.ColorFondo = f.Fondo == "propio" ? f.ColorFondo!.ToLowerInvariant() : null;
        n.TemaClaro = estilo.Claro;
        (n.Fuente, n.Esquinas, n.Vista) = (f.Fuente, f.Esquinas, f.Vista);
        n.Anuncio = f.Anuncio.Trim();
        n.Instagram = f.Instagram.TrimStart('@');
        n.Facebook = f.Facebook.TrimStart('@');
        negocios.Anotar(UsuarioId, "Cambió la apariencia de la tienda", "");
        await db.SaveChangesAsync();
        if (n.LogoUrl != logo) imagenes.Borrar(logo);
        if (n.PortadaUrl != portada) imagenes.Borrar(portada);
        Avisar("Apariencia guardada. Así se ve ahora tu tienda.");
        return Ir("Apariencia");
    }

    /// <summary>Vuelve a los colores, letra y forma iniciales. Conserva logo, portada, anuncio y redes.</summary>
    [HttpPost]
    public async Task<IActionResult> RestablecerApariencia()
    {
        var n = Actual.Negocio!;
        (n.Acento, n.ColorAcento, n.TemaClaro, n.ColorFondo) = ("turquesa", null, false, null);
        (n.Fuente, n.Esquinas, n.Vista) = ("clasica", "suaves", "lista");
        negocios.Anotar(UsuarioId, "Restableció la apariencia de la tienda", "");
        await db.SaveChangesAsync();
        Avisar("La apariencia volvió a la inicial.");
        return Ir("Apariencia");
    }

    /// <summary>Colores para la vista previa, calculados igual que en la tienda. No guarda nada.</summary>
    [HttpGet]
    public IActionResult Muestra(string fondo = "oscuro", string? colorFondo = null, string acento = "turquesa", string? colorAcento = null)
    {
        var e = Services.Apariencia.Calcular(fondo, colorFondo, acento, colorAcento);
        return Json(new { colores = e.Colores, claro = e.Claro, problemas = e.Problemas, contraste = Math.Round(Services.Apariencia.Contraste(e.Colores["acento"], e.Colores["fondo"]), 1) });
    }

    private async Task RevisarFuncionAsync(bool seApaga, System.Linq.Expressions.Expression<Func<Producto, bool>> usa, string nombre)
    {
        if (!seApaga) return;
        var lista = await db.Productos.Where(usa).OrderBy(p => p.Nombre).Select(p => p.Nombre).Take(4).ToListAsync();
        if (lista.Count > 0) ModelState.AddModelError("", $"No puedes apagar {nombre}: lo usan {string.Join(", ", lista)}{(lista.Count == 4 ? " y otros" : "")}.");
    }

    /// <summary>Copia las propiedades del formulario que también existen en el destino.</summary>
    private static void Copiar(object origen, object destino)
    {
        foreach (var p in typeof(AjustesForm).GetProperties())
            if (origen.GetType().GetProperty(p.Name) is { } a && destino.GetType().GetProperty(p.Name) is { } b) b.SetValue(destino, a.GetValue(origen));
    }

    [HttpPost]
    public async Task<IActionResult> Publicar(bool publicar)
    {
        if (publicar && await negocios.PendientesAsync() is { Count: > 0 } faltan) throw new ReglaException(string.Join(" ", faltan));
        Actual.Negocio!.Publicado = publicar;
        negocios.Anotar(UsuarioId, publicar ? "Publicó la tienda" : "Ocultó la tienda", "");
        await db.SaveChangesAsync();
        Avisar(publicar ? "Tu tienda ya está publicada." : "Tu tienda está oculta.");
        return Ir("Index");
    }

    public async Task<IActionResult> Equipo() => View((await db.Membresias.AsNoTracking().Include(m => m.Usuario).OrderBy(m => m.Rol).ToListAsync(),
        await db.Invitaciones.AsNoTracking().Where(i => i.UsadaEn == null && i.VenceEn > DateTime.UtcNow).ToListAsync()));

    [HttpPost]
    public async Task<IActionResult> Invitar([Required, EmailAddress] string correo, Rol rol)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(rol)) throw new ReglaException("Escribe un correo válido.");
        await negocios.InvitarAsync(correo, rol, UsuarioId, t => Url.Action("Invitacion", "Cuenta", new { area = "", negocio = (string?)null, token = t }, Request.Scheme)!);
        Avisar("Invitación enviada.");
        return Ir("Equipo");
    }

    [HttpPost]
    public async Task<IActionResult> CambiarRol(int id, Rol? rol)
    {
        if (Actual.Negocio!.EsDemo) throw new ReglaException("El equipo de la demostración no se cambia.");
        if (rol is { } r && !Enum.IsDefined(r)) throw new ReglaException("Elige un rol de la lista.");
        await negocios.CambiarRolAsync(id, rol, UsuarioId);
        Avisar("Equipo actualizado.");
        return Ir("Equipo");
    }

    [HttpPost]
    public async Task<IActionResult> BorrarInvitacion(int id)
    {
        await db.Invitaciones.Where(i => i.Id == id).ExecuteDeleteAsync();
        return Ir("Equipo");
    }

    public async Task<IActionResult> Registro() => View(await db.Auditorias.AsNoTracking().Include(a => a.Usuario).OrderByDescending(a => a.Id).Take(200).ToListAsync());
}
