using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Controllers;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

// Los formularios envían números con punto. El formato colombiano se aplica al mostrar (Formato.cs).
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddDbContext<TiendaContext>(o => o.UseSqlServer(config.GetConnectionString("TiendaConnection")));
builder.Services.AddScoped<NegocioActual>();
builder.Services.AddScoped<InventarioService>();
builder.Services.AddScoped<VentaService>();
builder.Services.AddScoped<CajaService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddScoped<NegocioService>();
builder.Services.AddScoped<ReporteService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Carrito>();
builder.Services.AddSingleton<DemoService>();
builder.Services.AddSingleton<IImagenes, ImagenesEnDisco>();
if (string.IsNullOrEmpty(config["Correo:Servidor"])) builder.Services.AddSingleton<ICorreo, CorreoEnCarpeta>();
else builder.Services.AddSingleton<ICorreo, CorreoSmtp>();
if (config.GetValue("TareasProgramadas", true)) builder.Services.AddHostedService<Tareas>();

builder.Services.AddIdentityCore<Usuario>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.SignIn.RequireConfirmedEmail = config.GetValue("Cuentas:ExigirCorreoConfirmado", true);
    o.Password.RequiredLength = 10;
    o.Password.RequireDigit = o.Password.RequireLowercase = o.Password.RequireUppercase = o.Password.RequireNonAlphanumeric = false;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
}).AddEntityFrameworkStores<TiendaContext>().AddSignInManager().AddDefaultTokenProviders()
  .AddErrorDescriber<ErroresEnEspanol>().AddPasswordValidator<LimiteBcrypt>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, HasherBcrypt>();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/cuenta/entrar";
    o.AccessDeniedPath = "/error/403";
    o.ReturnUrlParameter = "volver";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    if (!builder.Environment.IsDevelopment()) o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddAuthorization();

builder.Services.AddAntiforgery(o => o.HeaderName = "X-CSRF");
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.Filters.Add<ReglaFiltro>();
    var m = o.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Este dato es obligatorio.");
    m.SetValueIsInvalidAccessor(_ => "Revisa este dato.");
    m.SetAttemptedValueIsInvalidAccessor((_, _) => "Revisa este dato.");
    m.SetValueMustBeANumberAccessor(_ => "Escribe un número.");
    m.SetMissingBindRequiredValueAccessor(_ => "Este dato es obligatorio.");
    // Un texto vacío llega como "" y no como null; lo obligatorio se marca con [Required]
    o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    o.ModelMetadataDetailsProviders.Add(new TextoVacio());
});
builder.Services.AddRouting(o => { o.LowercaseUrls = true; });

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    var limite = config.GetValue("LimitePorMinuto", 15);
    o.AddPolicy("sensible", c => HttpMethods.IsGet(c.Request.Method)
        ? RateLimitPartition.GetNoLimiter("lectura")
        : RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "?",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limite, Window = TimeSpan.FromMinutes(1) }));
});
// Solo se activa si la aplicación queda detrás de un proxy de confianza que reemplaza estas cabeceras
if (config.GetValue<bool>("DetrasDeProxy"))
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });

var app = builder.Build();

if (await Comandos.EjecutarAsync(app, args)) return;

if (config.GetValue<bool>("DetrasDeProxy")) app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error/500");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.Use((c, siguiente) =>
{
    var h = c.Response.Headers;
    h.XContentTypeOptions = "nosniff";
    h["Referrer-Policy"] = "same-origin";
    h.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    return siguiente();
});
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<NegocioMiddleware>();
app.UseAuthorization();

app.MapAreaControllerRoute("panel", "Panel", "{negocio}/panel/{controller=Inicio}/{action=Index}/{id:int?}");
app.MapControllers();
app.Run();

public partial class Program;
