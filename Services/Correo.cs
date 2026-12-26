using System.Net;
using System.Net.Mail;

namespace TiendaVirtualYanten.Services;

public interface ICorreo { Task EnviarAsync(string para, string asunto, string texto); }

/// <summary>En desarrollo no se envía nada: cada correo queda como archivo en la carpeta correos/.</summary>
public class CorreoEnCarpeta(IWebHostEnvironment entorno, ILogger<CorreoEnCarpeta> registro) : ICorreo
{
    public async Task EnviarAsync(string para, string asunto, string texto)
    {
        var carpeta = Directory.CreateDirectory(Path.Combine(entorno.ContentRootPath, "correos"));
        var ruta = Path.Combine(carpeta.FullName, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.txt");
        await File.WriteAllTextAsync(ruta, $"Para: {para}\nAsunto: {asunto}\n\n{texto}\n");
        registro.LogInformation("Correo guardado en {Ruta}", ruta);
    }
}

public class CorreoSmtp(IConfiguration config) : ICorreo
{
    public async Task EnviarAsync(string para, string asunto, string texto)
    {
        var c = config.GetSection("Correo");
        using var smtp = new SmtpClient(c["Servidor"], c.GetValue("Puerto", 587))
        {
            EnableSsl = true, Credentials = new NetworkCredential(c["Usuario"], c["Clave"])
        };
        using var mensaje = new MailMessage(c["Desde"]!, para, asunto, texto);
        await smtp.SendMailAsync(mensaje);
    }
}
