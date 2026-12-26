using SkiaSharp;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

/// <summary>Para guardar en otro servicio al publicar, basta con otra implementación de esta interfaz.</summary>
public interface IImagenes
{
    /// <param name="lado">Medida máxima del lado más largo, en píxeles</param>
    Task<string> GuardarAsync(IFormFile archivo, int lado = 1000);
    void Borrar(string? url);
}

public class ImagenesEnDisco(IWebHostEnvironment entorno) : IImagenes
{
    private const string Prefijo = "/images/subidas/";
    private string Carpeta => Path.Combine(entorno.WebRootPath, "images", "subidas");

    public async Task<string> GuardarAsync(IFormFile archivo, int lado = 1000)
    {
        if (archivo.Length is 0 or > 5 * 1024 * 1024) throw new ReglaException("La imagen debe pesar máximo 5 MB.");
        using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria);
        memoria.Position = 0;

        // No se confía en el nombre ni en el tipo declarado: se lee el contenido y se crea un archivo nuevo
        using var codec = SKCodec.Create(memoria);
        if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            throw new ReglaException("Usa una imagen JPG, PNG o WebP.");
        if ((long)codec.Info.Width * codec.Info.Height > 40_000_000) throw new ReglaException("La imagen es demasiado grande.");
        using var original = SKBitmap.Decode(codec) ?? throw new ReglaException("No se pudo leer la imagen.");
        var escala = Math.Min(1f, (float)lado / Math.Max(original.Width, original.Height));
        var tamano = new SKImageInfo(Math.Max(1, (int)(original.Width * escala)), Math.Max(1, (int)(original.Height * escala)));
        using var reducida = original.Resize(tamano, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new ReglaException("No se pudo procesar la imagen.");
        using var imagen = SKImage.FromBitmap(reducida);
        using var datos = imagen.Encode(SKEncodedImageFormat.Webp, 82);

        Directory.CreateDirectory(Carpeta);
        var nombre = $"{Guid.NewGuid():N}.webp";
        await using var destino = File.Create(Path.Combine(Carpeta, nombre));
        datos.SaveTo(destino);
        return Prefijo + nombre;
    }

    public void Borrar(string? url)
    {
        if (url == null || !url.StartsWith(Prefijo)) return;
        var ruta = Path.Combine(Carpeta, Path.GetFileName(url));
        if (File.Exists(ruta)) File.Delete(ruta);
    }
}
