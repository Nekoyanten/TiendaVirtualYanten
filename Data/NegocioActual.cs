using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Data;

/// <summary>
/// El negocio de la petición en curso, tomado de la dirección.
/// Mientras no haya uno, las consultas de tablas de negocio no devuelven nada.
/// </summary>
public class NegocioActual
{
    public Negocio? Negocio { get; private set; }
    public int Id => Negocio?.Id ?? 0;
    public Rol? Rol { get; set; }
    public void Usar(Negocio negocio) { Negocio = negocio; Rol = null; }
}
