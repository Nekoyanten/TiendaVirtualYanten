using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Tests;

[Collection("base")]
public class AislamientoTests(BaseReal b)
{
    [Fact]
    public async Task Un_negocio_no_ve_ni_vende_lo_de_otro()
    {
        await using var a = await b.NegocioAsync();
        await using var otro = await b.NegocioAsync();
        var v = await a.ProductoAsync(stock: 5);
        Assert.Empty(await otro.Db.Productos.ToListAsync());
        await otro.Caja.AbrirAsync(otro.UsuarioId, 0);
        await Assert.ThrowsAsync<ReglaException>(() => otro.VenderAsync(v.Id, 1));
        await Assert.ThrowsAsync<ReglaException>(() => otro.EntrarAsync(v.Id, 1));
        Assert.Equal(5, (await a.LeerAsync(v.Id)).Existencias);
    }

    [Fact]
    public async Task La_base_rechaza_relaciones_entre_negocios()
    {
        await using var a = await b.NegocioAsync();
        await using var otro = await b.NegocioAsync();
        var ajena = await a.Db.Categorias.Select(c => c.Id).FirstAsync();
        otro.Db.Productos.Add(new Producto { Nombre = "Cruzado", CategoriaId = ajena });
        await Assert.ThrowsAsync<DbUpdateException>(() => otro.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Sin_negocio_no_hay_datos()
    {
        await using var a = await b.NegocioAsync();
        await a.ProductoAsync();
        await using var nadie = new Sesion(b, null, 0);
        Assert.False(await nadie.Db.Productos.AnyAsync());
        nadie.Db.Categorias.Add(new Categoria { Nombre = "x" });
        await Assert.ThrowsAnyAsync<Exception>(() => nadie.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task No_se_queda_sin_duenos()
    {
        await using var a = await b.NegocioAsync();
        var m = await a.Db.Membresias.AsNoTracking().FirstAsync();
        await Assert.ThrowsAsync<ReglaException>(() => a.Negocios.CambiarRolAsync(m.Id, Rol.Bodega, a.UsuarioId));
        await Assert.ThrowsAsync<ReglaException>(() => a.Negocios.CambiarRolAsync(m.Id, null, a.UsuarioId));
    }
}

[Collection("base")]
public class InventarioTests(BaseReal b)
{
    [Fact]
    public async Task El_costo_es_promedio_ponderado()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 10, costo: 1_000);
        await s.EntrarAsync(v.Id, 30, 2_000);
        Assert.Equal(1_750, (await s.LeerAsync(v.Id)).Costo);
        await s.CuadraAsync(v.Id);
    }

    [Fact]
    public async Task Sale_primero_lo_que_vence_primero_y_nunca_lo_vencido()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(ajustar: p => p.UsaLotes = true);
        await s.EntrarAsync(v.Id, 5, vence: Formato.Hoy.AddDays(30));
        await s.EntrarAsync(v.Id, 3, vence: Formato.Hoy.AddDays(5));
        await s.EntrarAsync(v.Id, 4, vence: Formato.Hoy.AddDays(-1));
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        await s.VenderAsync(v.Id, 4);
        var lotes = await s.Db.Lotes.AsNoTracking().Where(l => l.VarianteId == v.Id).OrderBy(l => l.Vence).Select(l => l.Cantidad).ToListAsync();
        Assert.Equal([4, 0, 4], lotes);
        await Assert.ThrowsAsync<ReglaException>(() => s.VenderAsync(v.Id, 5));
        await s.CuadraAsync(v.Id);
    }

    [Fact]
    public async Task Un_ajuste_no_deja_existencias_negativas_ni_toca_reservas()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 5);
        await s.Pedidos.CrearAsync(s.Datos(40_000), new Dictionary<int, decimal> { [v.Id] = 4 }, null);
        await Assert.ThrowsAsync<ReglaException>(() => s.Otra().Inventario.RegistrarAsync(new(v.Id, TipoMovimiento.Dano, 2, 0, "Se cayó"), s.UsuarioId));
        await s.Otra().Inventario.RegistrarAsync(new(v.Id, TipoMovimiento.Dano, 1, 0, "Se cayó"), s.UsuarioId);
        Assert.Equal(0, (await s.LeerAsync(v.Id)).Disponible);
        await s.CuadraAsync(v.Id);
    }

    [Fact]
    public async Task Cada_serial_se_vende_una_vez()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(ajustar: p => p.UsaSerial = true);
        await s.EntrarAsync(v.Id, 2, seriales: ["A1", "A2"]);
        await Assert.ThrowsAsync<ReglaException>(() => s.Otra().EntrarAsync(v.Id, 1, seriales: ["a1"]));
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        await Assert.ThrowsAsync<ReglaException>(() => s.VenderAsync(v.Id, 1));
        await s.VenderAsync(v.Id, 1, 10_000, "A1");
        await Assert.ThrowsAsync<ReglaException>(() => s.VenderAsync(v.Id, 1, 10_000, "A1"));
        Assert.Equal(1, (await s.LeerAsync(v.Id)).Existencias);
    }
}

[Collection("base")]
public class VentaTests(BaseReal b)
{
    [Fact]
    public async Task Diez_ventas_a_la_vez_de_la_ultima_unidad_dejan_una()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 1);
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        var r = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            try { await s.VenderAsync(v.Id, 1); return true; } catch (ReglaException) { return false; }
        }));
        Assert.Single(r, x => x);
        Assert.Equal(0, (await s.LeerAsync(v.Id)).Existencias);
        await s.CuadraAsync(v.Id);
    }

    [Fact]
    public async Task Mostrador_y_web_compiten_por_el_mismo_inventario()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 5);
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        async Task<bool> Intentar(Func<Task> f) { try { await f(); return true; } catch (ReglaException) { return false; } }
        var tareas = Enumerable.Range(0, 12).Select(i => i % 2 == 0
            ? Intentar(() => s.VenderAsync(v.Id, 1))
            : Intentar(async () => { await using var o = s.Otra(); await o.Pedidos.CrearAsync(s.Datos(10_000), new Dictionary<int, decimal> { [v.Id] = 1 }, null); }));
        Assert.Equal(5, (await Task.WhenAll(tareas)).Count(x => x));
        Assert.Equal(0, (await s.LeerAsync(v.Id)).Disponible);
    }

    [Fact]
    public async Task Repetir_el_envio_no_duplica_la_venta()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 5);
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        var c = s.Cobro(v.Id, 1, 10_000);
        var ids = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ => { await using var o = s.Otra(); return (await o.Ventas.CobrarAsync(c, s.UsuarioId, Rol.Dueno)).Id; }));
        Assert.Single(ids.Distinct());
        Assert.Equal(4, (await s.LeerAsync(v.Id)).Existencias);
    }

    [Fact]
    public async Task Guarda_precio_costo_e_impuesto_del_momento()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(11_900, 5, 7_000, p => p.Impuesto = Impuesto.Iva19);
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        var id = (await s.VenderAsync(v.Id, 2)).Id;
        await s.Db.Variantes.Where(x => x.Id == v.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.Precio, 1));
        var l = await s.Db.VentaLineas.AsNoTracking().SingleAsync(x => x.VentaId == id);
        Assert.Equal((11_900m, 7_000m, 20_000m, 3_800m), (l.Precio, l.Costo, l.Base, l.ValorImpuesto));
    }

    [Fact]
    public async Task El_cajero_no_pasa_su_descuento_maximo_ni_vende_sin_turno()
    {
        await using var s = await b.NegocioAsync(n => n.DescuentoMaxCajero = 10);
        var v = await s.ProductoAsync(stock: 5);
        await Assert.ThrowsAsync<ReglaException>(() => s.VenderAsync(v.Id, 1));
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        var c = s.Cobro(v.Id, 1, 10_000);
        await Assert.ThrowsAsync<ReglaException>(() => s.Ventas.CobrarAsync(c with { DescuentoPct = 11 }, s.UsuarioId, Rol.Cajero));
        Assert.Equal(9_000, (await s.Otra().Ventas.CobrarAsync(c with { DescuentoPct = 10 }, s.UsuarioId, Rol.Cajero)).Total);
    }

    [Fact]
    public async Task Anular_devuelve_lotes_y_dinero()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(ajustar: p => p.UsaLotes = true);
        await s.EntrarAsync(v.Id, 5, vence: Formato.Hoy.AddDays(9));
        await s.Caja.AbrirAsync(s.UsuarioId, 1_000);
        var venta = await s.VenderAsync(v.Id, 2);
        await s.Otra().Ventas.AnularAsync(venta.Id, "Error", s.UsuarioId, Rol.Dueno);
        await Assert.ThrowsAsync<ReglaException>(() => s.Otra().Ventas.AnularAsync(venta.Id, "Otra vez", s.UsuarioId, Rol.Dueno));
        Assert.Equal(5, (await s.LeerAsync(v.Id)).Existencias);
        await s.CuadraAsync(v.Id);
        Assert.True((await s.Otra().Caja.CerrarAsync(s.UsuarioId, 1_000, null)).Cerrado);
        var r = await s.Otra().Reportes.CrearAsync(Formato.Hoy, Formato.Hoy);
        Assert.Equal((0m, 0, 0m), (r.Total, r.Ventas, r.Ganancia));
    }

    [Fact]
    public async Task Devolver_por_partes_no_entrega_mas_de_lo_pagado()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(3_333, 5, 1_000, p => p.Impuesto = Impuesto.Iva19);
        await s.Caja.AbrirAsync(s.UsuarioId, 50_000);
        var venta = await s.VenderAsync(v.Id, 3);
        var linea = venta.Lineas[0].Id;
        Task Devolver(decimal q, bool aStock) => s.Otra().Ventas.DevolverAsync(venta.Id, [new(linea, q, aStock)], false, MedioPago.Transferencia, "No sirvió", s.UsuarioId, Rol.Dueno);
        await Devolver(1, true);
        await Devolver(1, false);
        await Assert.ThrowsAsync<ReglaException>(() => Devolver(2, true));
        await Devolver(1, true);
        Assert.Equal(9_999, await s.Db.Devoluciones.SumAsync(d => d.OtrosMedios));
        Assert.Equal(4, (await s.LeerAsync(v.Id)).Existencias);
        await s.CuadraAsync(v.Id);
    }

    [Fact]
    public async Task Dos_devoluciones_a_la_vez_dejan_una()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 1);
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        var venta = await s.VenderAsync(v.Id, 1);
        var r = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            await using var o = s.Otra();
            try { await o.Ventas.DevolverAsync(venta.Id, [new(venta.Lineas[0].Id, 1, true)], false, MedioPago.Efectivo, "x", s.UsuarioId, Rol.Dueno); return true; }
            catch (ReglaException) { return false; }
        }));
        Assert.Single(r, x => x);
        Assert.Equal(1, (await s.LeerAsync(v.Id)).Existencias);
    }
}

[Collection("base")]
public class CajaTests(BaseReal b)
{
    [Fact]
    public async Task El_cierre_exige_motivo_si_no_cuadra()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 5);
        await s.Caja.AbrirAsync(s.UsuarioId, 100_000);
        await Assert.ThrowsAsync<ReglaException>(() => s.Otra().Caja.AbrirAsync(s.UsuarioId, 0));
        await s.VenderAsync(v.Id, 2, 50_000);
        await s.Caja.MoverAsync(s.UsuarioId, true, 15_000, "Domiciliario");
        await s.Caja.MoverAsync(s.UsuarioId, false, 5_000, "Sencillo");
        await Assert.ThrowsAsync<ReglaException>(() => s.Otra().Caja.MoverAsync(s.UsuarioId, true, 500_000, "Mucho"));
        // 100.000 + 20.000 - 15.000 + 5.000
        Assert.Equal((false, -1_000m), await Cerrar(109_000, null));
        Assert.Equal((true, -1_000m), await Cerrar(109_000, "Faltó una moneda"));
        await Assert.ThrowsAsync<ReglaException>(() => s.VenderAsync(v.Id, 1));

        async Task<(bool, decimal)> Cerrar(decimal contado, string? motivo) { var r = await s.Otra().Caja.CerrarAsync(s.UsuarioId, contado, motivo); return (r.Cerrado, r.Diferencia); }
    }
}

[Collection("base")]
public class PedidoTests(BaseReal b)
{
    [Fact]
    public async Task Reserva_cobra_y_entrega()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 5);
        var p = await s.Pedidos.CrearAsync(s.Datos(30_000), new Dictionary<int, decimal> { [v.Id] = 3 }, null);
        Assert.Equal((5m, 3m), ((await s.LeerAsync(v.Id)).Existencias, (await s.LeerAsync(v.Id)).Reservado));
        await s.Caja.AbrirAsync(s.UsuarioId, 0);
        await Assert.ThrowsAsync<ReglaException>(() => s.VenderAsync(v.Id, 3));
        await s.Pedidos.AvanzarAsync(p.Id, EstadoPedido.Nuevo);
        await s.Pedidos.AvanzarAsync(p.Id, EstadoPedido.Confirmado);
        await Assert.ThrowsAsync<ReglaException>(() => s.Pedidos.AvanzarAsync(p.Id, EstadoPedido.Listo));
        await s.Otra().Ventas.CobrarPedidoAsync(p.Id, new(MedioPago.Efectivo, 30_000), [], s.UsuarioId);
        await Assert.ThrowsAsync<ReglaException>(() => s.Otra().Ventas.CobrarPedidoAsync(p.Id, new(MedioPago.Efectivo, 30_000), [], s.UsuarioId));
        await s.Pedidos.AvanzarAsync(p.Id, EstadoPedido.Listo);
        Assert.Equal((2m, 0m), ((await s.LeerAsync(v.Id)).Existencias, (await s.LeerAsync(v.Id)).Reservado));
        await s.CuadraAsync(v.Id);
    }

    [Fact]
    public async Task Vencido_o_cancelado_libera_una_sola_vez()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 5);
        var p = await s.Pedidos.CrearAsync(s.Datos(20_000), new Dictionary<int, decimal> { [v.Id] = 2 }, null);
        await s.Pedidos.VencerAsync(p.Id);
        Assert.Equal(2, (await s.LeerAsync(v.Id)).Reservado);
        await s.Db.Pedidos.Where(x => x.Id == p.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.VenceEn, DateTime.UtcNow.AddMinutes(-1)));
        await s.Pedidos.VencerAsync(p.Id);
        await s.Pedidos.VencerAsync(p.Id);
        await Assert.ThrowsAsync<ReglaException>(() => s.Pedidos.CancelarAsync(p.Id, "x"));
        Assert.Equal(0, (await s.LeerAsync(v.Id)).Reservado);
    }

    [Fact]
    public async Task Avisa_si_cambio_el_precio_y_no_deja_reservas()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 5);
        await Assert.ThrowsAsync<ReglaException>(() => s.Pedidos.CrearAsync(s.Datos(9_000), new Dictionary<int, decimal> { [v.Id] = 1 }, null));
        await Assert.ThrowsAsync<ReglaException>(() => s.Otra().Pedidos.CrearAsync(s.Datos(60_000), new Dictionary<int, decimal> { [v.Id] = 6 }, null));
        Assert.Equal(0, (await s.LeerAsync(v.Id)).Reservado);
    }

    [Fact]
    public async Task Doble_envio_crea_un_pedido()
    {
        await using var s = await b.NegocioAsync();
        var v = await s.ProductoAsync(stock: 5);
        var d = s.Datos(10_000);
        var ids = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ => { await using var o = s.Otra(); return (await o.Pedidos.CrearAsync(d, new Dictionary<int, decimal> { [v.Id] = 1 }, null)).Id; }));
        Assert.Single(ids.Distinct());
        Assert.Equal(1, (await s.LeerAsync(v.Id)).Reservado);
    }
}
