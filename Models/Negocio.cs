using Microsoft.AspNetCore.Identity;

namespace TiendaVirtualYanten.Models;

public class Usuario : IdentityUser<int>
{
    public string Nombre { get; set; } = "";
    public bool EsAdminPlataforma { get; set; }
}

public class Negocio
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Enlace { get; set; } = "";
    public string Lema { get; set; } = "";
    public TipoNegocio Tipo { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public bool Publicado { get; set; }
    public bool Suspendido { get; set; }
    public bool EsDemo { get; set; }

    // Funciones que el negocio activa según lo que vende
    public bool UsaVariantes { get; set; }
    public bool UsaCodigos { get; set; }
    public bool UsaMedida { get; set; }
    public bool UsaVencimientos { get; set; }
    public bool UsaSeriales { get; set; }
    public bool UsaGarantia { get; set; }

    // Apariencia: los colores se calculan y verifican en Services/Apariencia.cs
    /// <summary>Un nombre de la lista de acentos, o "propio" para usar <see cref="ColorAcento"/>.</summary>
    public string Acento { get; set; } = "turquesa";
    public string? ColorAcento { get; set; }
    public bool TemaClaro { get; set; }
    /// <summary>Si tiene valor, reemplaza el fondo claro u oscuro y el tema se deduce de él.</summary>
    public string? ColorFondo { get; set; }
    public string Fuente { get; set; } = "clasica";
    public string Esquinas { get; set; } = "suaves";
    public string Vista { get; set; } = "lista";
    public string? LogoUrl { get; set; }
    public string? PortadaUrl { get; set; }
    /// <summary>Una frase corta en una franja sobre la tienda, como "Domicilio gratis los viernes".</summary>
    public string Anuncio { get; set; } = "";

    // Contacto
    public string Horario { get; set; } = "";
    public string WhatsApp { get; set; } = "";
    public string Instagram { get; set; } = "";
    public string Facebook { get; set; } = "";

    // Pedidos y pagos
    public bool AceptaRecoger { get; set; } = true;
    public bool AceptaDomicilio { get; set; }
    public decimal TarifaDomicilio { get; set; }
    public decimal PedidoMinimo { get; set; }
    public bool AceptaEfectivo { get; set; } = true;
    public bool AceptaTarjeta { get; set; }
    public bool AceptaTransferencia { get; set; }
    public string DatosTransferencia { get; set; } = "";
    public int HorasVencePedido { get; set; } = 24;
    public decimal DescuentoMaxCajero { get; set; }

    // Datos para una futura facturación electrónica
    public bool PersonaJuridica { get; set; }
    public string TipoDocumento { get; set; } = "CC";
    public string Documento { get; set; } = "";
    public string RazonSocial { get; set; } = "";
    public bool ResponsableIva { get; set; }
    public string Direccion { get; set; } = "";
    public string Municipio { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Telefono { get; set; } = "";

    public int UltimaVenta { get; set; }
    public int UltimoPedido { get; set; }
    public int UltimaDevolucion { get; set; }

    public void ActivarSegunTipo()
    {
        UsaVariantes = Tipo == TipoNegocio.Ropa;
        UsaCodigos = Tipo is TipoNegocio.Barrio or TipoNegocio.Tecnologia;
        UsaMedida = UsaVencimientos = Tipo == TipoNegocio.Barrio;
        UsaSeriales = UsaGarantia = Tipo == TipoNegocio.Tecnologia;
    }
}

public class Membresia : EntidadNegocio
{
    public Negocio? Negocio { get; set; }
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public Rol Rol { get; set; }
}

public class Invitacion : EntidadNegocio
{
    public string Correo { get; set; } = "";
    public Rol Rol { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime VenceEn { get; set; }
    public DateTime? UsadaEn { get; set; }
}

public class Auditoria : EntidadNegocio
{
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public string Accion { get; set; } = "";
    public string Detalle { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
}
