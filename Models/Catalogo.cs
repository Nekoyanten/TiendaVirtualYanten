namespace TiendaVirtualYanten.Models;

public class Categoria : EntidadNegocio
{
    public string Nombre { get; set; } = "";
}

public class Proveedor : EntidadNegocio
{
    public string Nombre { get; set; } = "";
    public string Documento { get; set; } = "";
    public string Telefono { get; set; } = "";
}

public class Producto : EntidadNegocio
{
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }
    public string? ImagenUrl { get; set; }
    public Impuesto Impuesto { get; set; }
    public bool Activo { get; set; } = true;

    /// <summary>Vacío si se vende por unidad; si no, kg, L o m.</summary>
    public string Medida { get; set; } = "";
    public decimal Paso { get; set; } = 1;
    public bool UsaLotes { get; set; }
    public bool UsaSerial { get; set; }
    public int GarantiaMeses { get; set; }

    public string Opcion1 { get; set; } = "";
    public string Opcion2 { get; set; } = "";
    public List<Variante> Variantes { get; set; } = [];
}

/// <summary>Lo que realmente se vende y se cuenta. Todo producto tiene al menos una.</summary>
public class Variante : EntidadNegocio
{
    public int ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public string Valor1 { get; set; } = "";
    public string Valor2 { get; set; } = "";
    public decimal Precio { get; set; }
    public string? Codigo { get; set; }
    public string Referencia { get; set; } = "";
    public decimal StockMinimo { get; set; }
    public bool Activa { get; set; } = true;

    // Solo InventarioService cambia estos valores
    public decimal Existencias { get; set; }
    public decimal Reservado { get; set; }
    public decimal Costo { get; set; }

    public decimal Disponible => Existencias - Reservado;
    public string Valores => string.Join(" / ", new[] { Valor1, Valor2 }.Where(v => v != ""));
    public string NombreCompleto => Producto?.Nombre + (Valores == "" ? "" : ", " + Valores);
}

public class Lote : EntidadNegocio
{
    public int VarianteId { get; set; }
    public Variante? Variante { get; set; }
    public string Codigo { get; set; } = "";
    public DateOnly Vence { get; set; }
    public decimal Cantidad { get; set; }
}

public class UnidadSerial : EntidadNegocio
{
    public int VarianteId { get; set; }
    public Variante? Variante { get; set; }
    public string Serial { get; set; } = "";
    public EstadoSerial Estado { get; set; }
    public int? VentaLineaId { get; set; }
    public VentaLinea? VentaLinea { get; set; }
}

/// <summary>Historial del inventario. No se edita ni se borra.</summary>
public class Movimiento : EntidadNegocio
{
    public int VarianteId { get; set; }
    public Variante? Variante { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public decimal Cantidad { get; set; }
    public decimal Costo { get; set; }
    public string Motivo { get; set; } = "";
    public int? ProveedorId { get; set; }
    public Proveedor? Proveedor { get; set; }
    public int? LoteId { get; set; }
    public Lote? Lote { get; set; }
    public int? VentaId { get; set; }
    public Venta? Venta { get; set; }
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
}
