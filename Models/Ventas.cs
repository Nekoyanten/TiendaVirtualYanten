namespace TiendaVirtualYanten.Models;

public class Turno : EntidadNegocio
{
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public decimal Base { get; set; }
    public DateTime AbiertoEn { get; set; } = DateTime.UtcNow;
    public DateTime? CerradoEn { get; set; }
    public decimal? Esperado { get; set; }
    public decimal? Contado { get; set; }
    public string MotivoDiferencia { get; set; } = "";
    /// <summary>Se toca en cada operación para que cobrar y cerrar no ocurran a la vez.</summary>
    public int Version { get; set; }
}

public class MovimientoCaja : EntidadNegocio
{
    public int TurnoId { get; set; }
    public Turno? Turno { get; set; }
    public decimal Valor { get; set; }
    public string Motivo { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
}

public class Cliente : EntidadNegocio
{
    public int? UsuarioId { get; set; }
    public string Nombre { get; set; } = "";
    public string Celular { get; set; } = "";
    public string Correo { get; set; } = "";
    public string TipoDocumento { get; set; } = "";
    public string Documento { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Municipio { get; set; } = "";
    public DateTime? AutorizoDatosEn { get; set; }
}

public class Venta : EntidadNegocio
{
    public int Numero { get; set; }
    public string Codigo { get; set; } = "";
    public Guid Clave { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public int? TurnoId { get; set; }
    public Turno? Turno { get; set; }
    public int? ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public int? PedidoId { get; set; }
    public Pedido? Pedido { get; set; }

    public decimal Base { get; set; }
    public decimal Impuestos { get; set; }
    public decimal Descuento { get; set; }
    public decimal Domicilio { get; set; }
    public decimal DomicilioDevuelto { get; set; }
    public decimal Redondeo { get; set; }
    /// <summary>Lo que pagó el cliente: líneas + domicilio + redondeo.</summary>
    public decimal Total { get; set; }
    public bool Anulada { get; set; }

    public List<VentaLinea> Lineas { get; set; } = [];
    public List<Pago> Pagos { get; set; } = [];
    public List<Devolucion> Devoluciones { get; set; } = [];
}

/// <summary>Copia los datos del producto al vender: cambiarlo después no altera la venta.</summary>
public class VentaLinea : EntidadNegocio
{
    public int VentaId { get; set; }
    public Venta? Venta { get; set; }
    public int VarianteId { get; set; }
    public Variante? Variante { get; set; }
    public string Descripcion { get; set; } = "";
    public string Medida { get; set; } = "";
    public decimal Cantidad { get; set; }
    public decimal Precio { get; set; }
    public decimal Costo { get; set; }
    public decimal Descuento { get; set; }
    public Impuesto Impuesto { get; set; }
    public decimal Tarifa { get; set; }
    public decimal Base { get; set; }
    public decimal ValorImpuesto { get; set; }
    public decimal Total { get; set; }
    public int GarantiaMeses { get; set; }
    public decimal CantidadDevuelta { get; set; }
    public decimal TotalDevuelto { get; set; }
    public List<UnidadSerial> Seriales { get; set; } = [];
}

public class Pago : EntidadNegocio
{
    public int VentaId { get; set; }
    public Venta? Venta { get; set; }
    public MedioPago Medio { get; set; }
    public decimal Valor { get; set; }
    public decimal Recibido { get; set; }
}

public class Devolucion : EntidadNegocio
{
    public int Numero { get; set; }
    public int VentaId { get; set; }
    public Venta? Venta { get; set; }
    public int? TurnoId { get; set; }
    public Turno? Turno { get; set; }
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string Motivo { get; set; } = "";
    public bool EsAnulacion { get; set; }
    public decimal Efectivo { get; set; }
    public decimal OtrosMedios { get; set; }
    /// <summary>Venta sin impuestos y costo revertidos, para calcular la ganancia.</summary>
    public decimal Base { get; set; }
    public decimal Costo { get; set; }
    public decimal Total => Efectivo + OtrosMedios;
}

public class Pedido : EntidadNegocio
{
    public int Numero { get; set; }
    public string Codigo { get; set; } = "";
    public Guid Clave { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime VenceEn { get; set; }
    public EstadoPedido Estado { get; set; }
    public bool Pagado { get; set; }
    public string MotivoCancelacion { get; set; } = "";
    public int? UsuarioId { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public MedioPago Medio { get; set; }
    public bool EsDomicilio { get; set; }
    public string Direccion { get; set; } = "";
    public string Nota { get; set; } = "";
    public decimal Domicilio { get; set; }
    public decimal Total { get; set; }
    public List<PedidoLinea> Lineas { get; set; } = [];
}

public class PedidoLinea : EntidadNegocio
{
    public int PedidoId { get; set; }
    public Pedido? Pedido { get; set; }
    public int VarianteId { get; set; }
    public Variante? Variante { get; set; }
    public string Descripcion { get; set; } = "";
    public string Medida { get; set; } = "";
    public decimal Cantidad { get; set; }
    public decimal Precio { get; set; }
    public decimal Total { get; set; }
}
