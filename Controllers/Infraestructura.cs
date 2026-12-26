using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Controllers;

/// <summary>Toma el negocio de la dirección. Desde aquí, todas las consultas quedan limitadas a él.</summary>
public class NegocioMiddleware(RequestDelegate siguiente)
{
    public async Task InvokeAsync(HttpContext c, TiendaContext db, NegocioActual actual)
    {
        if (c.GetRouteValue("negocio") is string enlace)
        {
            var negocio = await db.Negocios.FirstOrDefaultAsync(n => n.Enlace == enlace);
            if (negocio == null) { c.Response.StatusCode = 404; return; }
            actual.Usar(negocio);
        }
        await siguiente(c);
    }
}

public abstract class ControladorBase : Controller
{
    protected int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected int? UsuarioIdOpcional => User.Identity?.IsAuthenticated == true ? UsuarioId : null;
    protected void Avisar(string texto) => TempData["Aviso"] = texto;
}

/// <summary>Base del panel: exige sesión y pertenecer al negocio de la dirección.</summary>
[Area("Panel"), Authorize, TypeFilter(typeof(MiembroFiltro))]
public abstract class PanelController : ControladorBase
{
    protected NegocioActual Actual => HttpContext.RequestServices.GetRequiredService<NegocioActual>();
    protected Rol Rol => Actual.Rol!.Value;
    protected bool EsDueno => Rol == Rol.Dueno;
    protected IActionResult Ir(string accion, string? control = null, int? id = null) =>
        RedirectToAction(accion, control, new { area = "Panel", negocio = Actual.Negocio!.Enlace, id });
}

public class MiembroFiltro(TiendaContext db, NegocioActual actual, ITempDataDictionaryFactory temporales) : IAsyncAuthorizationFilter
{
    // Se ejecuta después de [Authorize] y antes que [Solo]
    public async Task OnAuthorizationAsync(AuthorizationFilterContext c)
    {
        if (c.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) is not { } id) return;
        var usuarioId = int.Parse(id);
        var m = await db.Membresias.AsNoTracking().FirstOrDefaultAsync(x => x.UsuarioId == usuarioId);
        // 404 y no 403: no se confirma nada sobre un negocio ajeno
        if (m == null) { c.Result = new NotFoundResult(); return; }
        actual.Rol = m.Rol;
        var solo = c.ActionDescriptor.EndpointMetadata.OfType<SoloAttribute>();
        if (solo.Any(s => !s.Roles.Contains(m.Rol))) { c.Result = new StatusCodeResult(403); return; }
        if (actual.Negocio!.Suspendido && !HttpMethods.IsGet(c.HttpContext.Request.Method))
            c.Result = ReglaFiltro.Resultado(c.HttpContext, temporales, "Este negocio está suspendido. Solo puedes consultar.");
    }
}

/// <summary>Limita un controlador o una acción a ciertos roles.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SoloAttribute(params Rol[] roles) : Attribute { public Rol[] Roles => roles; }

/// <summary>Convierte una regla incumplida en un mensaje para la persona. Los demás errores no se muestran.</summary>
public class ReglaFiltro(ITempDataDictionaryFactory temporales) : IExceptionFilter
{
    public void OnException(ExceptionContext c)
    {
        if (c.Exception is not ReglaException e) return;
        c.ExceptionHandled = true;
        c.Result = Resultado(c.HttpContext, temporales, e.Message);
    }

    public static IActionResult Resultado(HttpContext http, ITempDataDictionaryFactory temporales, string mensaje)
    {
        if (http.Request.HasJsonContentType()) return new BadRequestObjectResult(new { error = mensaje });
        temporales.GetTempData(http)["Error"] = mensaje;
        var volver = "/";
        if (Uri.TryCreate(http.Request.Headers.Referer, UriKind.Absolute, out var u) && u.Authority == http.Request.Host.Value) volver = u.PathAndQuery;
        return new LocalRedirectResult(volver.StartsWith("//") ? "/" : volver);
    }
}

public class TextoVacio : IDisplayMetadataProvider
{
    // Un correo opcional vacío sí pasa a null: "" no es un correo válido y daría error
    public void CreateDisplayMetadata(DisplayMetadataProviderContext c) =>
        c.DisplayMetadata.ConvertEmptyStringToNull = c.Key.ModelType != typeof(string) || c.Attributes.OfType<System.ComponentModel.DataAnnotations.EmailAddressAttribute>().Any();
}

/// <summary>Carrito en una cookie cifrada por tienda. Solo guarda qué y cuánto; los precios salen de la base.</summary>
public class Carrito(IHttpContextAccessor acceso, IDataProtectionProvider proteccion, NegocioActual actual)
{
    private readonly IDataProtector _p = proteccion.CreateProtector("carrito", actual.Id.ToString());
    private HttpContext Http => acceso.HttpContext!;
    private string Nombre => "carrito-" + actual.Id;

    public Dictionary<int, decimal> Leer()
    {
        try
        {
            if (Http.Request.Cookies[Nombre] is not { } c) return [];
            return _p.Unprotect(c).Split(';', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':'))
                .ToDictionary(x => int.Parse(x[0]), x => decimal.Parse(x[1]));
        }
        catch (Exception e) when (e is System.Security.Cryptography.CryptographicException or FormatException) { return []; }
    }

    public void Guardar(Dictionary<int, decimal> c)
    {
        var o = new CookieOptions
        {
            HttpOnly = true, IsEssential = true, SameSite = SameSiteMode.Lax, Secure = Http.Request.IsHttps,
            Path = "/" + actual.Negocio!.Enlace, MaxAge = TimeSpan.FromDays(14)
        };
        if (c.Count == 0) Http.Response.Cookies.Delete(Nombre, o);
        else Http.Response.Cookies.Append(Nombre, _p.Protect(string.Join(';', c.Select(x => $"{x.Key}:{x.Value}"))), o);
    }
}
