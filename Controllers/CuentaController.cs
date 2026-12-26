using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Controllers;

public class EntrarForm
{
    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress(ErrorMessage = "Escribe un correo válido.")] public string Correo { get; set; } = "";
    [Required(ErrorMessage = "Escribe tu contraseña.")] public string Clave { get; set; } = "";
    public string Volver { get; set; } = "";
}

public class RegistroForm : EntrarForm
{
    [Required(ErrorMessage = "Escribe tu nombre."), StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    public string Nombre { get; set; } = "";
}

public class RestablecerForm
{
    public string Correo { get; set; } = "";
    public string Token { get; set; } = "";
    [Required(ErrorMessage = "Escribe la nueva contraseña.")] public string Clave { get; set; } = "";
}

public class NegocioForm
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(60, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 60 caracteres.")]
    public string Nombre { get; set; } = "";
    [Required(ErrorMessage = "Escribe el enlace.")] public string Enlace { get; set; } = "";
    public TipoNegocio Tipo { get; set; }
}

[EnableRateLimiting("sensible")]
public class CuentaController(UserManager<Usuario> usuarios, SignInManager<Usuario> ingreso, NegocioService negocios, ICorreo correo, IConfiguration config) : ControladorBase
{
    private string Local(string? url) => Url.IsLocalUrl(url) ? url! : "/cuenta";
    private static string Codificar(string t) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(t));
    private static string Decodificar(string t)
    {
        try { return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(t)); } catch (FormatException) { return ""; }
    }

    [HttpGet("/cuenta"), Authorize]
    public async Task<IActionResult> Index()
    {
        ViewBag.Usuario = await usuarios.GetUserAsync(User);
        return View(await negocios.DeUsuarioAsync(UsuarioId));
    }

    [HttpGet("/cuenta/entrar")]
    public IActionResult Entrar(string? volver) => View(new EntrarForm { Volver = volver ?? "" });

    [HttpPost("/cuenta/entrar")]
    public async Task<IActionResult> Entrar(EntrarForm f)
    {
        if (!ModelState.IsValid) return View(f);
        var r = await ingreso.PasswordSignInAsync(f.Correo, f.Clave, true, true);
        if (r.Succeeded) return LocalRedirect(Local(f.Volver));
        ModelState.AddModelError("", r.IsLockedOut ? "Demasiados intentos. Espera 10 minutos."
            : r.IsNotAllowed ? "Confirma tu correo antes de entrar. Revisa tu bandeja." : "Correo o contraseña incorrectos.");
        return View(f);
    }

    [HttpGet("/registro")]
    public IActionResult Registro(string? volver) => View(new RegistroForm { Volver = volver ?? "/cuenta/negocio" });

    [HttpPost("/registro")]
    public async Task<IActionResult> Registro(RegistroForm f)
    {
        if (!ModelState.IsValid) return View(f);
        var u = new Usuario { UserName = f.Correo.Trim(), Email = f.Correo.Trim(), Nombre = f.Nombre.Trim() };
        var r = await usuarios.CreateAsync(u, f.Clave);
        if (!r.Succeeded)
        {
            foreach (var e in r.Errors.Select(e => e.Description).Distinct()) ModelState.AddModelError("", e);
            return View(f);
        }
        var token = Codificar(await usuarios.GenerateEmailConfirmationTokenAsync(u));
        await correo.EnviarAsync(u.Email, "Confirma tu correo", $"Hola, {u.Nombre}.\nConfirma tu cuenta aquí:\n{Url.Action("Confirmar", "Cuenta", new { id = u.Id, token, volver = f.Volver }, Request.Scheme)}");
        if (usuarios.Options.SignIn.RequireConfirmedEmail)
            return View("Mensaje", ("Revisa tu correo", "Te enviamos un enlace para activar la cuenta."));
        await ingreso.SignInAsync(u, true);
        return LocalRedirect(Local(f.Volver));
    }

    [HttpGet("/cuenta/confirmar")]
    public async Task<IActionResult> Confirmar(int id, string token, string? volver)
    {
        var u = await usuarios.FindByIdAsync(id.ToString());
        if (u == null || !(await usuarios.ConfirmEmailAsync(u, Decodificar(token ?? ""))).Succeeded)
            return View("Mensaje", ("El enlace no funciona", "Venció o ya se usó. Intenta entrar o recuperar tu contraseña."));
        Avisar("Correo confirmado. Ya puedes entrar.");
        return RedirectToAction("Entrar", new { volver });
    }

    [HttpGet("/cuenta/olvido")]
    public IActionResult Olvido() => View();

    [HttpPost("/cuenta/olvido")]
    public async Task<IActionResult> Olvido([Required, EmailAddress] string correoCuenta)
    {
        if (ModelState.IsValid && await usuarios.FindByEmailAsync(correoCuenta) is { PasswordHash: not null } u)
        {
            var token = Codificar(await usuarios.GeneratePasswordResetTokenAsync(u));
            await correo.EnviarAsync(u.Email!, "Cambia tu contraseña", $"Abre este enlace para elegir una nueva contraseña:\n{Url.Action("Restablecer", "Cuenta", new { correo = u.Email, token }, Request.Scheme)}\n\nSi no lo pediste, ignora este mensaje.");
        }
        // La respuesta es la misma exista o no la cuenta
        return View("Mensaje", ("Revisa tu correo", "Si hay una cuenta con ese correo, te enviamos un enlace para cambiar la contraseña."));
    }

    [HttpGet("/cuenta/restablecer")]
    public IActionResult Restablecer(string correo, string token) => View(new RestablecerForm { Correo = correo, Token = token });

    [HttpPost("/cuenta/restablecer")]
    public async Task<IActionResult> Restablecer(RestablecerForm f)
    {
        if (!ModelState.IsValid) return View(f);
        var u = await usuarios.FindByEmailAsync(f.Correo);
        var r = u?.PasswordHash == null ? IdentityResult.Failed(new ErroresEnEspanol().InvalidToken()) : await usuarios.ResetPasswordAsync(u, Decodificar(f.Token), f.Clave);
        if (r.Succeeded) { Avisar("Contraseña cambiada. Ya puedes entrar."); return RedirectToAction("Entrar"); }
        foreach (var e in r.Errors) ModelState.AddModelError("", e.Description);
        return View(f);
    }

    [HttpPost("/cuenta/salir")]
    public async Task<IActionResult> Salir()
    {
        await ingreso.SignOutAsync();
        return Redirect("/");
    }

    [HttpPost("/cuenta/demo")]
    public async Task<IActionResult> Demo(string rol, string enlace)
    {
        if (!config.GetValue<bool>("Demo:Activa")) return NotFound();
        var u = await usuarios.FindByEmailAsync(rol switch { "cajero" => DemoService.Cajero, "bodega" => DemoService.Bodega, _ => DemoService.Dueno });
        if (u == null) return NotFound();
        var m = (await negocios.DeUsuarioAsync(u.Id)).FirstOrDefault(m => m.Negocio!.Enlace == enlace && m.Negocio.EsDemo);
        if (m == null) return NotFound();
        await ingreso.SignInAsync(u, false);
        return RedirectToAction("Index", "Inicio", new { area = "Panel", negocio = enlace });
    }

    [HttpGet("/cuenta/negocio"), Authorize]
    public IActionResult Negocio() => View(new NegocioForm());

    [HttpPost("/cuenta/negocio"), Authorize]
    public async Task<IActionResult> Negocio(NegocioForm f)
    {
        if (!ModelState.IsValid) return View(f);
        if ((await usuarios.GetUserAsync(User))!.PasswordHash == null) throw new ReglaException("Las cuentas de demostración no crean negocios. Crea tu propia cuenta.");
        try
        {
            var n = await negocios.CrearAsync(UsuarioId, f.Nombre, f.Enlace, f.Tipo);
            Avisar("Tu negocio está creado. Agrega tu primer producto.");
            return RedirectToAction("Editar", "Productos", new { area = "Panel", negocio = n.Enlace });
        }
        catch (ReglaException e) { ModelState.AddModelError("Enlace", e.Message); return View(f); }
    }

    [HttpGet("/cuenta/invitacion/{token}"), Authorize]
    public async Task<IActionResult> Invitacion(string token) => await negocios.BuscarInvitacionAsync(token) is { } i
        ? View((i, token)) : View("Mensaje", ("La invitación no funciona", "Venció o ya se usó. Pide una nueva."));

    [HttpPost("/cuenta/invitacion/{token}"), Authorize, ActionName("Invitacion")]
    public async Task<IActionResult> AceptarInvitacion(string token)
    {
        var u = (await usuarios.GetUserAsync(User))!;
        var n = await negocios.AceptarAsync(token, u);
        return RedirectToAction("Index", "Inicio", new { area = "Panel", negocio = n.Enlace });
    }
}
