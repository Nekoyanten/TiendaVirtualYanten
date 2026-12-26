using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Tests;

/// <summary>La aplicación completa, con la configuración de producción.</summary>
[Collection("base")]
public class WebTests(BaseReal b) : IDisposable
{
    private readonly WebApplicationFactory<Program> _app = new WebApplicationFactory<Program>().WithWebHostBuilder(w =>
    {
        w.UseEnvironment("Production");
        w.UseSetting("ConnectionStrings:TiendaConnection", b.Conexion);
        w.UseSetting("Cuentas:ExigirCorreoConfirmado", "false");
        w.UseSetting("TareasProgramadas", "false");
        w.UseSetting("LimitePorMinuto", "6");
    });
    public void Dispose() => _app.Dispose();

    private HttpClient Cliente() => _app.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });

    private static async Task<string> TokenAsync(HttpClient c, string url) =>
        Regex.Match(await c.GetStringAsync(url), "__RequestVerificationToken\"[^>]*value=\"([^\"]+)").Groups[1].Value;

    private static async Task<HttpResponseMessage> EnviarAsync(HttpClient c, string desde, string hacia, params (string, string)[] datos)
    {
        var campos = datos.ToDictionary(x => x.Item1, x => x.Item2);
        campos["__RequestVerificationToken"] = await TokenAsync(c, desde);
        return await c.PostAsync(hacia, new FormUrlEncodedContent(campos));
    }

    private async Task<(HttpClient, int)> CuentaAsync()
    {
        var c = Cliente();
        var correo = Guid.NewGuid().ToString("N") + "@example.com";
        var r = await EnviarAsync(c, "/registro", "/registro", ("Nombre", "Persona"), ("Correo", correo), ("Clave", "clave-de-prueba"), ("Volver", "/cuenta"));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        await using var s = new Sesion(b, null, 0);
        return (c, await s.Db.Users.Where(u => u.Email == correo).Select(u => u.Id).SingleAsync());
    }

    private static async Task MiembroAsync(Sesion s, int usuarioId, Rol rol)
    {
        s.Db.Membresias.Add(new Membresia { UsuarioId = usuarioId, Rol = rol });
        await s.Db.SaveChangesAsync();
    }

    [Theory]
    [InlineData(Rol.Cajero, "caja,ventas,pedidos", "inventario,productos,ajustes,ajustes/equipo,ajustes/apariencia,inicio/csv,caja/turnos,productos/editar")]
    [InlineData(Rol.Bodega, "inventario,pedidos,inventario/mover", "caja,ventas,productos,ajustes,ajustes/apariencia,inicio/csv")]
    [InlineData(Rol.Dueno, "caja,ventas,pedidos,inventario,productos,ajustes,ajustes/equipo,ajustes/apariencia,inicio/csv,ajustes/registro", "")]
    public async Task Cada_rol_ve_solo_lo_suyo(Rol rol, string permitidas, string negadas)
    {
        await using var s = await b.NegocioAsync();
        var (c, id) = await CuentaAsync();
        await MiembroAsync(s, id, rol);
        var panel = $"/{s.Actual.Negocio!.Enlace}/panel/";
        foreach (var p in permitidas.Split(',')) Assert.Equal((p, HttpStatusCode.OK), (p, (await c.GetAsync(panel + p)).StatusCode));
        foreach (var p in negadas.Split(',', StringSplitOptions.RemoveEmptyEntries)) Assert.Equal((p, HttpStatusCode.Forbidden), (p, (await c.GetAsync(panel + p)).StatusCode));
    }

    [Fact]
    public async Task El_panel_ajeno_no_existe_y_sin_sesion_pide_entrar()
    {
        await using var s = await b.NegocioAsync();
        var (c, _) = await CuentaAsync();
        var panel = $"/{s.Actual.Negocio!.Enlace}/panel/ventas";
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync(panel)).StatusCode);
        Assert.StartsWith("/cuenta/entrar", (await Cliente().GetAsync(panel)).Headers.Location!.PathAndQuery);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/no-existe-ese-negocio")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/plataforma")).StatusCode);
    }

    [Fact]
    public async Task Sin_token_CSRF_no_se_cambia_nada()
    {
        await using var s = await b.NegocioAsync();
        var (c, id) = await CuentaAsync();
        await MiembroAsync(s, id, Rol.Dueno);
        var panel = $"/{s.Actual.Negocio!.Enlace}/panel/";
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync(panel + "caja/abrir", new FormUrlEncodedContent([new("valorBase", "0")]))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync(panel + "caja/cobrar", new { })).StatusCode);
        Assert.False(await s.Db.Turnos.AnyAsync());
    }

    [Fact]
    public async Task Un_cliente_compra_sin_cuenta()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 3);
        var c = Cliente();
        var t = "/" + s.Actual.Negocio!.Enlace;
        Assert.Contains($"action=\"{t}/carrito\"", await c.GetStringAsync(t));
        await EnviarAsync(c, t, t + "/carrito", ("id", v.Id.ToString()), ("signo", "1"));
        await EnviarAsync(c, t, t + "/carrito", ("id", v.Id.ToString()), ("signo", "1"));
        var r = await EnviarAsync(c, t + "/datos", t + "/datos", ("Clave", Guid.NewGuid().ToString()), ("SubtotalVisto", "20000"), ("Nombre", "Ana <b>"), ("Celular", "3001112233"),
            ("Correo", ""), ("Domicilio", "false"), ("Medio", "Efectivo"), ("Autoriza", "true"));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Contains("recibido", await c.GetStringAsync(r.Headers.Location));
        Assert.Equal(2, (await s.LeerAsync(v.Id)).Reservado);
        Assert.Equal("Ana <b>", await s.Db.Clientes.Select(x => x.Nombre).SingleAsync());
    }

    [Fact]
    public async Task Suspendido_cierra_la_tienda_y_deja_el_panel_en_consulta()
    {
        await using var s = await b.NegocioAsync(n => n.Suspendido = true);
        var (c, id) = await CuentaAsync();
        await MiembroAsync(s, id, Rol.Dueno);
        var t = "/" + s.Actual.Negocio!.Enlace;
        Assert.Contains("no está abierta", await c.GetStringAsync(t));
        await EnviarAsync(c, t + "/panel/caja", t + "/panel/caja/abrir", ("valorBase", "0"));
        Assert.False(await s.Db.Turnos.AnyAsync());
    }

    [Fact]
    public async Task Frena_muchos_intentos_y_no_muestra_detalles()
    {
        var c = Cliente();
        var estados = new List<HttpStatusCode>();
        for (var i = 0; i < 8; i++) estados.Add((await EnviarAsync(c, "/cuenta/entrar", "/cuenta/entrar", ("Correo", "nadie@example.com"), ("Clave", "x"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, estados[0]);
        Assert.Equal(HttpStatusCode.TooManyRequests, estados[^1]);
        var r = await c.GetAsync("/");
        Assert.Contains("default-src 'self'", r.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task El_dueno_cambia_la_apariencia_y_la_tienda_la_muestra()
    {
        await using var s = await b.NegocioAsync();
        var (c, id) = await CuentaAsync();
        await MiembroAsync(s, id, Rol.Dueno);
        var t = "/" + s.Actual.Negocio!.Enlace;
        var r = await EnviarAsync(c, t + "/panel/ajustes/apariencia", t + "/panel/ajustes/apariencia",
            ("Fondo", "propio"), ("ColorFondo", "#F6EFE6"), ("Acento", "lavanda"), ("Fuente", "moderna"), ("Esquinas", "redondas"),
            ("Vista", "cuadricula"), ("Anuncio", "  Domicilio gratis <hoy>  "), ("Instagram", "@mi.tienda"), ("Facebook", ""));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);

        var html = await Cliente().GetStringAsync(t);
        Assert.Contains("data-fuente=\"moderna\" data-esquinas=\"redondas\" data-vista=\"cuadricula\"", html);
        Assert.Contains("Domicilio gratis &lt;hoy&gt;</p>", html);
        Assert.Contains("https://www.instagram.com/mi.tienda", html);
        var hoja = Regex.Match(html, $"href=\"({t}/estilo.css\\?v=[0-9a-f]{{10}})\"").Groups[1].Value;
        var css = await Cliente().GetAsync(hoja);
        Assert.Equal("text/css", css.Content.Headers.ContentType!.MediaType);
        Assert.Contains("--fondo:#f6efe6", await css.Content.ReadAsStringAsync());
        Assert.Contains("immutable", css.Headers.CacheControl!.ToString());

        await using var o = s.Otra();
        var n = await o.Db.Negocios.SingleAsync(x => x.Id == s.Actual.Id);
        Assert.True(n.TemaClaro);
        Assert.Equal(("Domicilio gratis <hoy>", "mi.tienda", null), (n.Anuncio, n.Instagram, n.ColorAcento));
        Assert.True(await o.Db.Auditorias.AnyAsync(a => a.Accion.Contains("apariencia")));
    }

    [Fact]
    public async Task Un_acento_ilegible_no_se_guarda()
    {
        await using var s = await b.NegocioAsync();
        var (c, id) = await CuentaAsync();
        await MiembroAsync(s, id, Rol.Dueno);
        var t = "/" + s.Actual.Negocio!.Enlace + "/panel/ajustes/apariencia";
        var r = await EnviarAsync(c, t, t, ("Fondo", "claro"), ("Acento", "propio"), ("ColorAcento", "#ffff00"),
            ("Fuente", "clasica"), ("Esquinas", "suaves"), ("Vista", "lista"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("se lee mal", await r.Content.ReadAsStringAsync());
        await using var o = s.Otra();
        Assert.Equal("turquesa", await o.Db.Negocios.Where(x => x.Id == s.Actual.Id).Select(x => x.Acento).SingleAsync());

        var muestra = await c.GetFromJsonAsync<System.Text.Json.JsonElement>(t.Replace("apariencia", "muestra") + "?fondo=claro&acento=propio&colorAcento=%23ffff00");
        Assert.Equal(1, muestra.GetProperty("problemas").GetArrayLength());
    }

    [Fact]
    public async Task La_hoja_de_estilo_se_sirve_aunque_la_tienda_este_cerrada()
    {
        await using var s = await b.NegocioAsync(n => n.Publicado = false);
        var r = await Cliente().GetAsync($"/{s.Actual.Negocio!.Enlace}/estilo.css");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.StartsWith(":root{color-scheme:dark", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task En_produccion_no_hay_entrada_de_demostracion() =>
        Assert.Equal(HttpStatusCode.NotFound, (await EnviarAsync(Cliente(), "/cuenta/olvido", "/cuenta/demo", ("rol", "dueno"), ("enlace", "x"))).StatusCode);
}
