namespace TiendaVirtualYanten.Models;

/// <summary>Todo lo que pertenece a un negocio. El contexto filtra y protege estas tablas.</summary>
public abstract class EntidadNegocio
{
    public int Id { get; set; }
    public int NegocioId { get; set; }
}

public enum TipoNegocio { Otro, Ropa, Barrio, Tecnologia }
public enum Rol { Dueno, Cajero, Bodega }
public enum Impuesto { Excluido, Exento, Iva5, Iva19, Consumo8 }
public enum MedioPago { Efectivo, Tarjeta, Transferencia }
public enum EstadoPedido { Nuevo, Confirmado, Listo, Entregado, Cancelado }
public enum EstadoSerial { Disponible, Vendido, Baja }

public enum TipoMovimiento
{
    Entrada, Venta, Devolucion, Sobrante, Faltante, Dano, Perdida, Vencimiento
}

/// <summary>Error que la persona puede entender y corregir. Su mensaje se muestra en pantalla.</summary>
public class ReglaException(string mensaje) : Exception(mensaje);
