using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

/// <summary>Comandos de terminal: migrar, cargar-demo y crear-admin.</summary>
public static class Comandos
{
    /// <returns>true si la aplicación debe terminar después del comando.</returns>
    public static async Task<bool> EjecutarAsync(WebApplication app, string[] args)
    {
        var comando = args.FirstOrDefault(a => a is "migrar" or "cargar-demo" or "crear-admin");
        var automatico = app.Configuration.GetValue<bool>("PrepararAlArrancar");
        if (comando == null && !automatico) return false;

        using (var a = app.Services.CreateScope())
            await a.ServiceProvider.GetRequiredService<TiendaContext>().Database.MigrateAsync();
        var demo = app.Services.GetRequiredService<DemoService>();

        if (comando == null)
        {
            if (app.Configuration.GetValue<bool>("Demo:Activa") && !await demo.ExisteAsync())
            {
                app.Logger.LogInformation("Cargando los negocios de demostración. Solo ocurre la primera vez.");
                await demo.ReiniciarAsync();
            }
            return false;
        }
        if (comando == "cargar-demo") await demo.ReiniciarAsync();
        if (comando == "crear-admin") await CrearAdminAsync(app);
        Console.WriteLine($"Listo: {comando}");
        return true;
    }

    private static async Task CrearAdminAsync(WebApplication app)
    {
        var correo = app.Configuration["Admin:Correo"];
        var clave = app.Configuration["Admin:Clave"];
        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(clave))
            throw new InvalidOperationException("Define Admin:Correo y Admin:Clave con dotnet user-secrets.");
        using var a = app.Services.CreateScope();
        var usuarios = a.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var u = await usuarios.FindByEmailAsync(correo);
        IdentityResult r;
        if (u == null)
        {
            u = new Usuario { UserName = correo, Email = correo, Nombre = "Administrador", EmailConfirmed = true, EsAdminPlataforma = true };
            r = await usuarios.CreateAsync(u, clave);
        }
        else
        {
            u.EsAdminPlataforma = true;
            r = await usuarios.UpdateAsync(u);
        }
        if (!r.Succeeded) throw new InvalidOperationException(string.Join(" ", r.Errors.Select(e => e.Description)));
    }
}
