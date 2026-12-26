using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

public record DatosPedido(Guid Clave, string Nombre, string Celular, string Correo, bool EsDomicilio, string Direccion,
    MedioPago Medio, string Nota, decimal TotalVisto, string TipoDocumento = "", string Documento = "");

public class PedidoService(TiendaContext db, NegocioActual actual, InventarioService inventario)
{
    public const int MaximoLineas = 50;

    public async Task<Pedido> CrearAsync(DatosPedido d, IReadOnlyDictionary<int, decimal> carrito, int? usuarioId)
    {
        var n = actual.Negocio!;
        if (!n.Publicado || n.Suspendido) throw new ReglaException("Esta tienda no está recibiendo pedidos.");
        if (await db.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.Clave == d.Clave) is { } repetido) return repetido;
        if (carrito.Count is 0 or > MaximoLineas) throw new ReglaException("Tu pedido está vacío o tiene demasiados productos.");
        if (d.EsDomicilio ? !n.AceptaDomicilio : !n.AceptaRecoger) throw new ReglaException("Elige una forma de entrega disponible.");
        if (d.EsDomicilio && string.IsNullOrWhiteSpace(d.Direccion)) throw new ReglaException("Escribe la dirección de entrega.");
        if (d.Medio switch { MedioPago.Efectivo => !n.AceptaEfectivo, MedioPago.Tarjeta => !n.AceptaTarjeta, _ => !n.AceptaTransferencia })
            throw new ReglaException("Elige un medio de pago disponible.");

        if (d.Documento != "" && !Documentos.Tipos.Any(t => t.Codigo == d.TipoDocumento)) throw new ReglaException("Elige el tipo de documento.");
        if (d.Documento != "" && d.TipoDocumento == "NIT" && Documentos.DigitoVerificacion(d.Documento.Trim()) == null)
            throw new ReglaException("Escribe el NIT solo con números y sin dígito de verificación.");

        await using var tx = await db.Database.BeginTransactionAsync();
        var pedido = new Pedido
        {
            Clave = d.Clave, Codigo = VentaService.NuevoCodigo(), UsuarioId = usuarioId, Medio = d.Medio, EsDomicilio = d.EsDomicilio,
            Direccion = d.EsDomicilio ? d.Direccion.Trim() : "", Nota = d.Nota.Trim(), VenceEn = DateTime.UtcNow.AddHours(n.HorasVencePedido),
            Domicilio = d.EsDomicilio ? n.TarifaDomicilio : 0
        };
        foreach (var (id, cantidad) in carrito.OrderBy(x => x.Key))
        {
            var v = await inventario.BuscarAsync(id);
            if (!v.Activa || !v.Producto!.Activo) throw new ReglaException($"{v.NombreCompleto} ya no está a la venta. Quítalo del pedido.");
            InventarioService.ValidarCantidad(v, cantidad);
            if (cantidad % v.Producto.Paso != 0) throw new ReglaException($"Revisa la cantidad de {v.NombreCompleto}.");
            await inventario.ReservarAsync(v, cantidad);
            pedido.Lineas.Add(new PedidoLinea
            {
                VarianteId = id, Descripcion = v.NombreCompleto, Medida = v.Producto.Medida, Cantidad = cantidad,
                Precio = v.Precio, Total = Dinero.APeso(v.Precio * cantidad)
            });
        }
        var subtotal = pedido.Lineas.Sum(l => l.Total);
        if (subtotal < n.PedidoMinimo) throw new ReglaException($"El pedido mínimo es {Formato.Pesos(n.PedidoMinimo)}.");
        pedido.Total = subtotal + pedido.Domicilio;
        if (pedido.Total != d.TotalVisto) throw new ReglaException("Cambió un precio. Revisa el nuevo total y confirma otra vez.");

        pedido.Cliente = await ClienteAsync(d, usuarioId);
        await db.Negocios.Where(x => x.Id == n.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.UltimoPedido, x => x.UltimoPedido + 1));
        pedido.Numero = await db.Negocios.Where(x => x.Id == n.Id).Select(x => x.UltimoPedido).SingleAsync();
        db.Pedidos.Add(pedido);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            // Doble envío simultáneo: gana el primero y este devuelve el mismo pedido
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            if (await db.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.Clave == d.Clave) is { } primero) return primero;
            throw;
        }
        await tx.CommitAsync();
        return pedido;
    }

    private async Task<Cliente> ClienteAsync(DatosPedido d, int? usuarioId)
    {
        var (nombre, celular) = (d.Nombre.Trim(), d.Celular.Trim());
        var c = await db.Clientes.FirstOrDefaultAsync(x => x.Celular == celular && x.Nombre == nombre && x.UsuarioId == usuarioId);
        if (c == null) db.Clientes.Add(c = new Cliente { Nombre = nombre, Celular = celular, UsuarioId = usuarioId });
        if (d.Correo != "") c.Correo = d.Correo.Trim();
        if (d.EsDomicilio) c.Direccion = d.Direccion.Trim();
        if (d.Documento != "") (c.TipoDocumento, c.Documento) = (d.TipoDocumento, d.Documento.Trim());
        c.AutorizoDatosEn = DateTime.UtcNow;
        return c;
    }

    public static EstadoPedido? Siguiente(EstadoPedido e) => e switch
    {
        EstadoPedido.Nuevo => EstadoPedido.Confirmado, EstadoPedido.Confirmado => EstadoPedido.Listo,
        EstadoPedido.Listo => EstadoPedido.Entregado, _ => null
    };

    public async Task AvanzarAsync(int id, EstadoPedido desde)
    {
        var hacia = Siguiente(desde) ?? throw new ReglaException("Este pedido ya terminó.");
        var n = await db.Pedidos.Where(p => p.Id == id && p.Estado == desde && (hacia != EstadoPedido.Entregado || p.Pagado))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Estado, hacia));
        if (n != 1) throw new ReglaException(hacia == EstadoPedido.Entregado
            ? "Registra el pago antes de marcarlo como entregado." : "El pedido cambió. Revisa su estado actual.");
    }

    public Task CancelarAsync(int id, string motivo) => CerrarAsync(id, motivo, false);
    public Task VencerAsync(int id) => CerrarAsync(id, "Nadie lo atendió a tiempo", true);

    private async Task CerrarAsync(int id, string motivo, bool porVencimiento)
    {
        if (string.IsNullOrWhiteSpace(motivo)) throw new ReglaException("Escribe el motivo.");
        var ahora = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync();
        var n = await db.Pedidos.Where(p => p.Id == id && !p.Pagado && p.Estado < EstadoPedido.Entregado
                && (!porVencimiento || p.Estado == EstadoPedido.Nuevo && p.VenceEn <= ahora))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Estado, EstadoPedido.Cancelado).SetProperty(p => p.MotivoCancelacion, motivo.Trim()));
        if (n != 1)
        {
            if (porVencimiento) return;
            throw new ReglaException("Un pedido pagado se cancela con una devolución de su venta.");
        }
        foreach (var l in await db.PedidoLineas.AsNoTracking().Where(l => l.PedidoId == id).OrderBy(l => l.VarianteId).ToListAsync())
            await inventario.LiberarAsync(l.VarianteId, l.Cantidad);
        await tx.CommitAsync();
    }
}
