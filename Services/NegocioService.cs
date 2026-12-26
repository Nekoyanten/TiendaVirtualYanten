using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

public partial class NegocioService(TiendaContext db, NegocioActual actual, ICorreo correo)
{
    private static readonly HashSet<string> Reservadas =
        ["registro", "cuenta", "plataforma", "panel", "privacidad", "error", "admin", "api", "css", "js", "fonts", "images", "favicon", "salud", "demo", "comprobante"];

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex FormaEnlace();

    public static void ValidarEnlace(string enlace)
    {
        if (enlace.Length is < 3 or > 40 || !FormaEnlace().IsMatch(enlace))
            throw new ReglaException("El enlace usa entre 3 y 40 minúsculas, números o guiones.");
        if (Reservadas.Contains(enlace)) throw new ReglaException("Ese enlace está reservado. Prueba con otro.");
    }

    public async Task<Negocio> CrearAsync(int usuarioId, string nombre, string enlace, TipoNegocio tipo, bool demo = false)
    {
        enlace = enlace.Trim().ToLowerInvariant();
        ValidarEnlace(enlace);
        if (await db.Negocios.AnyAsync(n => n.Enlace == enlace)) throw new ReglaException("Ese enlace ya está en uso. Prueba con otro.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var negocio = new Negocio { Nombre = nombre.Trim(), Enlace = enlace, Tipo = tipo, EsDemo = demo };
        negocio.ActivarSegunTipo();
        db.Negocios.Add(negocio);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new ReglaException("Ese enlace ya está en uso. Prueba con otro."); }
        actual.Usar(negocio);
        db.Membresias.Add(new Membresia { UsuarioId = usuarioId, Rol = Rol.Dueno });
        db.Categorias.Add(new Categoria { Nombre = "General" });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return negocio;
    }

    /// <summary>Negocios donde trabaja la persona. Salta el filtro porque todavía no hay uno elegido.</summary>
    public Task<List<Membresia>> DeUsuarioAsync(int usuarioId) =>
        db.Membresias.IgnoreQueryFilters().AsNoTracking().Include(m => m.Negocio)
            .Where(m => m.UsuarioId == usuarioId).OrderBy(m => m.Negocio!.Nombre).ToListAsync();

    public async Task InvitarAsync(string correoInvitado, Rol rol, int usuarioId, Func<string, string> url)
    {
        if (actual.Negocio!.EsDemo) throw new ReglaException("Los negocios de demostración no envían invitaciones.");
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        db.Invitaciones.Add(new Invitacion { Correo = correoInvitado.Trim(), Rol = rol, TokenHash = Huella(token), VenceEn = DateTime.UtcNow.AddDays(7) });
        Anotar(usuarioId, "Invitó a una persona", $"{correoInvitado} como {rol.Texto()}");
        await db.SaveChangesAsync();
        await correo.EnviarAsync(correoInvitado, $"Invitación a {actual.Negocio.Nombre}",
            $"{actual.Negocio.Nombre} te invitó a trabajar como {rol.Texto()}.\nAcepta aquí (vence en 7 días):\n{url(token)}");
    }

    public Task<Invitacion?> BuscarInvitacionAsync(string token)
    {
        var h = Huella(token);
        return db.Invitaciones.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(i => i.TokenHash == h && i.UsadaEn == null && i.VenceEn > DateTime.UtcNow);
    }

    public async Task<Negocio> AceptarAsync(string token, Usuario usuario)
    {
        var i = await BuscarInvitacionAsync(token) ?? throw new ReglaException("La invitación venció o ya se usó.");
        if (!string.Equals(i.Correo, usuario.Email, StringComparison.OrdinalIgnoreCase))
            throw new ReglaException($"La invitación es para {i.Correo}. Entra con esa cuenta.");
        var negocio = await db.Negocios.FirstAsync(n => n.Id == i.NegocioId);
        actual.Usar(negocio);
        await using var tx = await db.Database.BeginTransactionAsync();
        if (await db.Invitaciones.Where(x => x.Id == i.Id && x.UsadaEn == null).ExecuteUpdateAsync(s => s.SetProperty(x => x.UsadaEn, DateTime.UtcNow)) != 1)
            throw new ReglaException("La invitación ya se usó.");
        if (await db.Membresias.AnyAsync(m => m.UsuarioId == usuario.Id)) throw new ReglaException("Ya haces parte de este negocio.");
        // El enlace solo llegó a ese correo: abrirlo demuestra que es suyo
        usuario.EmailConfirmed = true;
        db.Membresias.Add(new Membresia { UsuarioId = usuario.Id, Rol = i.Rol });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return negocio;
    }

    public async Task CambiarRolAsync(int membresiaId, Rol? rol, int usuarioId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // Bloquea el negocio: dos cambios a la vez no pueden dejarlo sin dueño
        await db.Negocios.Where(n => n.Id == actual.Id).ExecuteUpdateAsync(s => s.SetProperty(n => n.Nombre, n => n.Nombre));
        var m = await db.Membresias.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.Id == membresiaId) ?? throw new ReglaException("Esa persona ya no está en el equipo.");
        if (m.Rol == Rol.Dueno && rol != Rol.Dueno && await db.Membresias.CountAsync(x => x.Rol == Rol.Dueno) == 1)
            throw new ReglaException("El negocio necesita al menos un dueño.");
        if (await db.Turnos.AnyAsync(t => t.UsuarioId == m.UsuarioId && t.CerradoEn == null) && rol is (null or Rol.Bodega))
            throw new ReglaException("Esa persona tiene un turno de caja abierto. Debe cerrarlo primero.");
        if (rol == null) db.Membresias.Remove(m); else m.Rol = rol.Value;
        Anotar(usuarioId, rol == null ? "Quitó a una persona" : "Cambió un rol", $"{m.Usuario!.Email} {rol?.Texto()}");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    /// <summary>Lista lo que falta para poder abrir la tienda al público.</summary>
    public async Task<List<string>> PendientesAsync()
    {
        var n = actual.Negocio!;
        List<string> faltan = [];
        if (!await db.Productos.AnyAsync(p => p.Activo)) faltan.Add("Crea al menos un producto activo.");
        if (!n.AceptaEfectivo && !n.AceptaTarjeta && !n.AceptaTransferencia) faltan.Add("Elige un medio de pago.");
        if (!n.AceptaRecoger && !n.AceptaDomicilio) faltan.Add("Elige una forma de entrega.");
        return faltan;
    }

    public void Anotar(int usuarioId, string accion, string detalle) =>
        db.Auditorias.Add(new Auditoria { UsuarioId = usuarioId, Accion = accion, Detalle = detalle });

    private static string Huella(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
