using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

public record ItemVenta(int VarianteId, decimal Cantidad, List<string>? Seriales = null);
/// <summary>En efectivo, Valor es lo que entregó el cliente; en los demás medios, lo cobrado.</summary>
public record PagoVenta(MedioPago Medio, decimal Valor);
public record Comprador(string TipoDocumento, string Documento, string Nombre, string Correo = "");
public record Cobro(Guid Clave, List<ItemVenta> Items, List<PagoVenta> Pagos, decimal DescuentoPct = 0, Comprador? Comprador = null);
public record ItemDevuelto(int LineaId, decimal Cantidad, bool AStock, List<string>? Seriales = null);

public class VentaService(TiendaContext db, NegocioActual actual, InventarioService inventario, CajaService caja)
{
    private record Renglon(Variante Variante, decimal Cantidad, decimal Precio, List<string> Seriales);

    public static string NuevoCodigo() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    /// <summary>Venta de mostrador. Exige turno abierto.</summary>
    public async Task<Venta> CobrarAsync(Cobro c, int usuarioId, Rol rol)
    {
        if (c.Items.Count is 0 or > 200) throw new ReglaException("Agrega al menos un producto.");
        var maximo = rol == Rol.Dueno ? 100 : actual.Negocio!.DescuentoMaxCajero;
        if (c.DescuentoPct < 0 || c.DescuentoPct > maximo)
            throw new ReglaException($"El descuento máximo permitido es {Formato.Cantidad(maximo)} %.");

        await using var tx = await db.Database.BeginTransactionAsync();
        var turno = await caja.BloquearAsync(usuarioId) ?? throw new ReglaException("Abre un turno antes de vender.");
        if (await db.Ventas.AsNoTracking().FirstOrDefaultAsync(v => v.Clave == c.Clave) is { } repetida) return repetida;

        List<Renglon> renglones = [];
        foreach (var g in c.Items.GroupBy(i => i.VarianteId).OrderBy(g => g.Key))
        {
            var v = await inventario.BuscarAsync(g.Key);
            if (!v.Activa || !v.Producto!.Activo) throw new ReglaException($"{v.NombreCompleto} ya no está a la venta.");
            renglones.Add(new(v, g.Sum(i => i.Cantidad), v.Precio, InventarioService.Limpiar(g.SelectMany(i => i.Seriales ?? []))));
        }
        var venta = await CrearAsync(renglones, c.DescuentoPct, 0, c.Pagos, turno.Id, null, await CompradorAsync(c.Comprador), c.Clave, usuarioId);
        await tx.CommitAsync();
        return venta;
    }

    /// <summary>Registra el pago de un pedido web: la reserva se convierte en venta.</summary>
    public async Task<Venta> CobrarPedidoAsync(int pedidoId, PagoVenta pago, Dictionary<int, List<string>> seriales, int usuarioId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var tomado = await db.Pedidos.Where(p => p.Id == pedidoId && !p.Pagado && p.Estado != EstadoPedido.Cancelado && p.Estado != EstadoPedido.Entregado)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Pagado, true)
                .SetProperty(p => p.Estado, p => p.Estado == EstadoPedido.Nuevo ? EstadoPedido.Confirmado : p.Estado));
        if (tomado != 1) throw new ReglaException("Este pedido ya se pagó o se canceló.");
        var p = await db.Pedidos.AsNoTracking().Include(x => x.Lineas).FirstAsync(x => x.Id == pedidoId);

        var turno = await caja.BloquearAsync(usuarioId);
        if (turno == null && pago.Medio == MedioPago.Efectivo) throw new ReglaException("Abre un turno para recibir efectivo.");

        List<Renglon> renglones = [];
        foreach (var l in p.Lineas.OrderBy(l => l.VarianteId))
            renglones.Add(new(await inventario.BuscarAsync(l.VarianteId), l.Cantidad, l.Precio,
                InventarioService.Limpiar(seriales.GetValueOrDefault(l.VarianteId))));
        var venta = await CrearAsync(renglones, 0, p.Domicilio, [pago], turno?.Id, p.Id, p.ClienteId, Guid.NewGuid(), usuarioId);
        await tx.CommitAsync();
        return venta;
    }

    private async Task<Venta> CrearAsync(List<Renglon> renglones, decimal descuentoPct, decimal domicilio, List<PagoVenta> pagos,
        int? turnoId, int? pedidoId, int? clienteId, Guid clave, int usuarioId)
    {
        var venta = new Venta
        {
            Clave = clave, Codigo = NuevoCodigo(), UsuarioId = usuarioId, TurnoId = turnoId,
            PedidoId = pedidoId, ClienteId = clienteId, Domicilio = domicilio
        };
        List<(int VarianteId, decimal Costo, List<(int? LoteId, decimal Cantidad)> Partes)> salidas = [];

        foreach (var r in renglones)
        {
            var p = r.Variante.Producto!;
            InventarioService.ValidarCantidad(r.Variante, r.Cantidad);
            var (costo, partes) = await inventario.SacarVentaAsync(r.Variante, r.Cantidad, pedidoId != null);
            salidas.Add((r.Variante.Id, costo, partes));

            var bruto = Dinero.APeso(r.Precio * r.Cantidad);
            var descuento = Dinero.APeso(bruto * descuentoPct / 100);
            // Quien no es responsable de IVA no lo discrimina
            var impuesto = !actual.Negocio!.ResponsableIva && p.Impuesto is (Impuesto.Iva5 or Impuesto.Iva19)
                ? Impuesto.Excluido : p.Impuesto;
            var tarifa = Dinero.Tarifa(impuesto);
            var (b, imp) = Dinero.Separar(bruto - descuento, tarifa);
            var linea = new VentaLinea
            {
                VarianteId = r.Variante.Id, Descripcion = r.Variante.NombreCompleto, Medida = p.Medida, Cantidad = r.Cantidad,
                Precio = r.Precio, Costo = costo, Descuento = descuento, Impuesto = impuesto, Tarifa = tarifa,
                Base = b, ValorImpuesto = imp, Total = bruto - descuento, GarantiaMeses = p.GarantiaMeses
            };
            if (p.UsaSerial)
            {
                if (r.Seriales.Count != r.Cantidad) throw new ReglaException($"Elige el serial de cada {r.Variante.NombreCompleto}.");
                // La actualización condicional evita vender dos veces el mismo serial
                var n = await db.Seriales.Where(s => s.VarianteId == r.Variante.Id && r.Seriales.Contains(s.Serial) && s.Estado == EstadoSerial.Disponible)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Estado, EstadoSerial.Vendido));
                if (n != r.Seriales.Count) throw new ReglaException($"Un serial de {r.Variante.NombreCompleto} ya no está disponible.");
                linea.Seriales = await db.Seriales.Where(s => s.VarianteId == r.Variante.Id && r.Seriales.Contains(s.Serial)).ToListAsync();
            }
            venta.Lineas.Add(linea);
        }

        venta.Base = venta.Lineas.Sum(l => l.Base);
        venta.Impuestos = venta.Lineas.Sum(l => l.ValorImpuesto);
        venta.Descuento = venta.Lineas.Sum(l => l.Descuento);
        AplicarPagos(venta, pagos);

        await db.Negocios.Where(n => n.Id == actual.Id).ExecuteUpdateAsync(s => s.SetProperty(n => n.UltimaVenta, n => n.UltimaVenta + 1));
        venta.Numero = await db.Negocios.Where(n => n.Id == actual.Id).Select(n => n.UltimaVenta).SingleAsync();
        db.Ventas.Add(venta);
        await db.SaveChangesAsync();
        foreach (var (id, costo, partes) in salidas)
            foreach (var (lote, q) in partes)
                inventario.Anotar(id, TipoMovimiento.Venta, -q, costo, $"Venta {venta.Numero}", usuarioId, lote, venta.Id);
        await db.SaveChangesAsync();
        return venta;
    }

    /// <summary>Reparte los pagos. El cambio y el redondeo solo salen del efectivo.</summary>
    public static void AplicarPagos(Venta venta, List<PagoVenta> pagos)
    {
        var exacto = venta.Lineas.Sum(l => l.Total) + venta.Domicilio;
        if (pagos.Any(p => p.Valor < 0) || pagos.Select(p => p.Medio).Distinct().Count() != pagos.Count)
            throw new ReglaException("Revisa los pagos.");
        var otros = pagos.Where(p => p.Medio != MedioPago.Efectivo && p.Valor > 0).ToList();
        var falta = exacto - otros.Sum(p => p.Valor);
        if (falta < 0) throw new ReglaException("Lo cobrado con tarjeta o transferencia supera el total.");
        venta.Pagos.AddRange(otros.Select(p => new Pago { Medio = p.Medio, Valor = p.Valor, Recibido = p.Valor }));
        venta.Total = exacto;
        if (falta == 0) return;

        var efectivo = pagos.FirstOrDefault(p => p.Medio == MedioPago.Efectivo)
            ?? throw new ReglaException($"Faltan {Formato.Pesos(falta)} por cobrar.");
        var aCobrar = Dinero.ACincuenta(falta);
        if (efectivo.Valor < aCobrar) throw new ReglaException($"Faltan {Formato.Pesos(aCobrar - efectivo.Valor)} por cobrar.");
        venta.Redondeo = aCobrar - falta;
        venta.Total = exacto + venta.Redondeo;
        venta.Pagos.Add(new Pago { Medio = MedioPago.Efectivo, Valor = aCobrar, Recibido = efectivo.Valor });
    }

    private async Task<int?> CompradorAsync(Comprador? c)
    {
        if (c == null || string.IsNullOrWhiteSpace(c.Documento)) return null;
        var doc = c.Documento.Trim();
        if (string.IsNullOrWhiteSpace(c.Nombre)) throw new ReglaException("Escribe el nombre del comprador.");
        if (!Documentos.Tipos.Any(t => t.Codigo == c.TipoDocumento)) throw new ReglaException("Elige el tipo de documento.");
        if (c.TipoDocumento == "NIT" && Documentos.DigitoVerificacion(doc) == null) throw new ReglaException("Escribe el NIT solo con números y sin dígito de verificación.");
        var x = await db.Clientes.FirstOrDefaultAsync(k => k.TipoDocumento == c.TipoDocumento && k.Documento == doc);
        if (x == null) db.Clientes.Add(x = new Cliente { TipoDocumento = c.TipoDocumento, Documento = doc });
        x.Nombre = c.Nombre.Trim();
        if (!string.IsNullOrWhiteSpace(c.Correo)) x.Correo = c.Correo.Trim();
        await db.SaveChangesAsync();
        return x.Id;
    }

    // ── Anulaciones y devoluciones ──

    /// <summary>Revierte la venta completa mientras su turno siga abierto.</summary>
    public async Task AnularAsync(int ventaId, string motivo, int usuarioId, Rol rol)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await TomarAsync(ventaId);
        var venta = await CargarAsync(ventaId, rol, usuarioId);
        if (venta.TurnoId == null || await caja.BloquearTurnoAsync(venta.TurnoId.Value) == null)
            throw new ReglaException("El turno de esta venta ya cerró. Registra una devolución.");
        if (venta.Anulada || venta.Lineas.Any(l => l.CantidadDevuelta > 0) || venta.Devoluciones.Count > 0)
            throw new ReglaException("Esta venta ya tiene devoluciones.");

        var efectivo = venta.Pagos.Where(p => p.Medio == MedioPago.Efectivo).Sum(p => p.Valor);
        var items = venta.Lineas.Select(l => new ItemDevuelto(l.Id, l.Cantidad, true)).ToList();
        venta.Anulada = true;
        await RevertirAsync(venta, items, true, motivo, usuarioId, venta.TurnoId, efectivo, venta.Total - efectivo, true);
        await tx.CommitAsync();
    }

    public async Task DevolverAsync(int ventaId, List<ItemDevuelto> items, bool conDomicilio, MedioPago medio, string motivo, int usuarioId, Rol rol)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await TomarAsync(ventaId);
        var venta = await CargarAsync(ventaId, rol, usuarioId);
        if (venta.Anulada) throw new ReglaException("Esta venta está anulada.");
        items = items.Where(i => i.Cantidad > 0).ToList();
        if (items.Count == 0 && !conDomicilio) throw new ReglaException("Indica qué se devuelve.");
        if (conDomicilio && venta.Domicilio - venta.DomicilioDevuelto <= 0) throw new ReglaException("El domicilio ya se devolvió.");

        var turno = await caja.BloquearAsync(usuarioId);
        if (turno == null && medio == MedioPago.Efectivo) throw new ReglaException("Abre un turno para devolver efectivo.");
        var valor = items.Sum(i => ValorDevuelto(Linea(venta, i), i.Cantidad)) + (conDomicilio ? venta.Domicilio - venta.DomicilioDevuelto : 0);
        var efectivo = medio == MedioPago.Efectivo ? Dinero.ACincuenta(valor) : 0;
        if (efectivo > 0 && efectivo > await caja.EsperadoAsync(turno!)) throw new ReglaException("No hay suficiente efectivo en la caja.");
        await RevertirAsync(venta, items, conDomicilio, motivo, usuarioId, turno?.Id, efectivo, medio == MedioPago.Efectivo ? 0 : valor, false);
        await tx.CommitAsync();
    }

    /// <summary>Bloquea la venta: dos devoluciones simultáneas se atienden una después de otra.</summary>
    private Task TomarAsync(int ventaId) =>
        db.Ventas.Where(v => v.Id == ventaId).ExecuteUpdateAsync(s => s.SetProperty(v => v.Anulada, v => v.Anulada));

    private static VentaLinea Linea(Venta v, ItemDevuelto i) =>
        v.Lineas.FirstOrDefault(l => l.Id == i.LineaId) ?? throw new ReglaException("Ese producto no hace parte de la venta.");

    /// <summary>Al devolver lo último se entrega el saldo exacto, sin arrastrar redondeos.</summary>
    private static decimal ValorDevuelto(VentaLinea l, decimal cantidad) =>
        l.CantidadDevuelta + cantidad == l.Cantidad ? l.Total - l.TotalDevuelto : Dinero.APeso(l.Total * cantidad / l.Cantidad);

    private async Task RevertirAsync(Venta venta, List<ItemDevuelto> items, bool conDomicilio, string motivo, int usuarioId,
        int? turnoId, decimal efectivo, decimal otros, bool anulacion)
    {
        motivo = (motivo ?? "").Trim();
        if (motivo == "") throw new ReglaException("Escribe el motivo.");
        if (items.Select(i => i.LineaId).Distinct().Count() != items.Count) throw new ReglaException("Hay productos repetidos.");
        var d = new Devolucion
        {
            VentaId = venta.Id, TurnoId = turnoId, UsuarioId = usuarioId, Motivo = motivo, EsAnulacion = anulacion,
            Efectivo = efectivo, OtrosMedios = otros
        };
        foreach (var i in items.OrderBy(i => Linea(venta, i).VarianteId))
        {
            var l = Linea(venta, i);
            if (i.Cantidad > l.Cantidad - l.CantidadDevuelta) throw new ReglaException($"De {l.Descripcion} quedan {Formato.Cantidad(l.Cantidad - l.CantidadDevuelta)} por devolver.");
            if (l.Medida == "" && i.Cantidad != Math.Floor(i.Cantidad)) throw new ReglaException($"{l.Descripcion} se devuelve por unidades completas.");
            if (l.Seriales.Count > 0) DevolverSeriales(l, i);
            var valor = ValorDevuelto(l, i.Cantidad);
            d.Base += Dinero.Separar(valor, l.Tarifa).Base;
            // Lo dañado no recupera su costo: es una pérdida del negocio
            if (i.AStock) d.Costo += l.Costo * i.Cantidad;
            l.CantidadDevuelta += i.Cantidad;
            l.TotalDevuelto += valor;
            await inventario.ReingresarAsync(l, i.Cantidad, !i.AStock, $"{(anulacion ? "Anulación" : "Devolución")} de la venta {venta.Numero}: {motivo}", usuarioId);
        }
        if (conDomicilio) venta.DomicilioDevuelto = venta.Domicilio;

        await db.Negocios.Where(n => n.Id == actual.Id).ExecuteUpdateAsync(s => s.SetProperty(n => n.UltimaDevolucion, n => n.UltimaDevolucion + 1));
        d.Numero = await db.Negocios.Where(n => n.Id == actual.Id).Select(n => n.UltimaDevolucion).SingleAsync();
        db.Devoluciones.Add(d);
        db.Auditorias.Add(new Auditoria { UsuarioId = usuarioId, Accion = anulacion ? "Anuló una venta" : "Registró una devolución", Detalle = $"Venta {venta.Numero}, {Formato.Pesos(d.Total)}: {motivo}" });
        await db.SaveChangesAsync();

        if (venta.PedidoId != null && venta.Lineas.All(l => l.CantidadDevuelta == l.Cantidad))
            await db.Pedidos.Where(p => p.Id == venta.PedidoId && p.Estado != EstadoPedido.Entregado).ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Estado, EstadoPedido.Cancelado).SetProperty(p => p.MotivoCancelacion, motivo));
    }

    private static void DevolverSeriales(VentaLinea l, ItemDevuelto i)
    {
        var pendientes = l.Seriales.Where(s => s.Estado == EstadoSerial.Vendido).ToList();
        var pedidos = InventarioService.Limpiar(i.Seriales);
        var elegidos = i.Cantidad == pendientes.Count ? pendientes : pendientes.Where(s => pedidos.Contains(s.Serial)).ToList();
        if (elegidos.Count != i.Cantidad) throw new ReglaException($"Elige qué seriales de {l.Descripcion} se devuelven.");
        foreach (var s in elegidos)
        {
            s.Estado = i.AStock ? EstadoSerial.Disponible : EstadoSerial.Baja;
            s.VentaLineaId = null;
        }
    }

    private async Task<Venta> CargarAsync(int id, Rol rol, int usuarioId)
    {
        var v = await db.Ventas.Include(x => x.Lineas).ThenInclude(l => l.Seriales).Include(x => x.Pagos).Include(x => x.Devoluciones)
            .Include(x => x.Turno).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id) ?? throw new ReglaException("Esa venta no existe.");
        if (rol != Rol.Dueno && (v.Turno == null || v.Turno.CerradoEn != null || v.Turno.UsuarioId != usuarioId))
            throw new ReglaException("Solo el dueño puede devolver ventas de otros turnos.");
        return v;
    }
}
