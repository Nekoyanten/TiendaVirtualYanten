using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

/// <summary>Carga los negocios inventados de datos-demo/ usando los mismos servicios que un negocio real.</summary>
public class DemoService(IServiceScopeFactory fabrica, IWebHostEnvironment entorno)
{
    public const string Dueno = "dueno@example.com", Cajero = "cajero@example.com", Bodega = "bodega@example.com";

    private record ProductoDemo(string Nombre, string Categoria, string Dibujo, Impuesto Impuesto, JsonElement[][] Variantes,
        string Medida = "", decimal Paso = 1, int? Vence = null, int Garantia = 0, string? Serial = null, string Opcion = "");
    private record NegocioDemo(string Nombre, string Enlace, TipoNegocio Tipo, string Acento, bool Claro, string Lema, decimal Domicilio, List<ProductoDemo> Productos,
        string? Fondo = null, string Fuente = "clasica", string Esquinas = "suaves", string Vista = "lista", string Anuncio = "", string Instagram = "");

    public async Task<bool> ExisteAsync()
    {
        using var a = fabrica.CreateScope();
        return await a.ServiceProvider.GetRequiredService<TiendaContext>().Negocios.AnyAsync(n => n.EsDemo);
    }

    public async Task ReiniciarAsync()
    {
        await BorrarAsync();
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opciones.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        await using var archivo = File.OpenRead(Path.Combine(entorno.ContentRootPath, "datos-demo", "negocios.json"));
        foreach (var n in (await JsonSerializer.DeserializeAsync<List<NegocioDemo>>(archivo, opciones))!)
        {
            using var a = fabrica.CreateScope();
            await CargarAsync(a.ServiceProvider, n);
        }
    }

    private static async Task CargarAsync(IServiceProvider s, NegocioDemo datos)
    {
        var db = s.GetRequiredService<TiendaContext>();
        var usuarios = s.GetRequiredService<UserManager<Usuario>>();
        var dueno = await UsuarioAsync(usuarios, Dueno, "Laura Demo");
        var cajero = await UsuarioAsync(usuarios, Cajero, "Carlos Demo");
        var bodega = await UsuarioAsync(usuarios, Bodega, "María Demo");

        var n = await s.GetRequiredService<NegocioService>().CrearAsync(dueno, datos.Nombre, datos.Enlace, datos.Tipo, true);
        (n.Lema, n.Acento, n.TemaClaro, n.TarifaDomicilio) = (datos.Lema, datos.Acento, datos.Claro, datos.Domicilio);
        n.ColorFondo = datos.Fondo;
        if (datos.Fondo != null) n.TemaClaro = Apariencia.Calcular(n).Claro;
        (n.Fuente, n.Esquinas, n.Vista) = (datos.Fuente ?? "clasica", datos.Esquinas ?? "suaves", datos.Vista ?? "lista");
        (n.Anuncio, n.Instagram) = (datos.Anuncio ?? "", datos.Instagram ?? "");
        n.AceptaDomicilio = n.AceptaTransferencia = n.Publicado = n.ResponsableIva = true;
        n.DatosTransferencia = "Datos de ejemplo. No envíes dinero.";
        n.RazonSocial = datos.Nombre;
        n.Municipio = "Ciudad de ejemplo";
        n.DescuentoMaxCajero = 5;
        db.Membresias.AddRange(new Membresia { UsuarioId = cajero, Rol = Rol.Cajero }, new Membresia { UsuarioId = bodega, Rol = Rol.Bodega });
        var proveedor = new Proveedor { Nombre = "Distribuidora Demo" };
        db.Proveedores.Add(proveedor);
        await db.SaveChangesAsync();

        var inventario = s.GetRequiredService<InventarioService>();
        var categorias = new Dictionary<string, Categoria>();
        List<Variante> todas = [];
        foreach (var p in datos.Productos)
        {
            if (!categorias.TryGetValue(p.Categoria, out var c)) db.Categorias.Add(categorias[p.Categoria] = c = new Categoria { Nombre = p.Categoria });
            var producto = new Producto
            {
                Nombre = p.Nombre, Categoria = c, ImagenUrl = $"/images/demo/{p.Dibujo}.svg", Impuesto = p.Impuesto, Medida = p.Medida, Paso = p.Paso,
                UsaLotes = p.Vence != null, UsaSerial = p.Serial != null, GarantiaMeses = p.Garantia, Opcion1 = p.Opcion,
                Descripcion = "Producto inventado para la demostración.",
                Variantes = p.Variantes.Select(v => new Variante { Valor1 = v[0].GetString()!, Precio = v[1].GetDecimal(), StockMinimo = v[4].GetDecimal(), Codigo = v[5].GetString() }).ToList()
            };
            db.Productos.Add(producto);
            await db.SaveChangesAsync();
            foreach (var (v, d) in producto.Variantes.Zip(p.Variantes))
            {
                var q = d[3].GetDecimal();
                if (q == 0) continue;
                await inventario.RegistrarAsync(new(v.Id, TipoMovimiento.Entrada, q, d[2].GetDecimal(), "Inventario inicial", proveedor.Id, "L-1",
                    p.Vence is { } dias ? Formato.Hoy.AddDays(dias) : null,
                    Seriales: p.Serial == null ? null : Enumerable.Range(1, (int)q).Select(i => $"{p.Serial}-{1000 + i}").ToList()), bodega);
                todas.Add(v);
            }
        }
        db.Categorias.Remove(await db.Categorias.FirstAsync(c => c.Nombre == "General"));
        await db.SaveChangesAsync();
        await VentasAsync(s, db, todas, cajero, n);
    }

    /// <summary>Dos semanas de ventas con una semilla fija, para que el panel tenga algo que mostrar.</summary>
    private static async Task VentasAsync(IServiceProvider s, TiendaContext db, List<Variante> variantes, int cajero, Negocio n)
    {
        var ventas = s.GetRequiredService<VentaService>();
        var caja = s.GetRequiredService<CajaService>();
        var azar = new Random(n.Enlace.Length * 7);
        for (var dia = 13; dia >= 1; dia--)
        {
            await caja.AbrirAsync(cajero, 100_000);
            var turno = (await caja.AbiertoAsync(cajero))!.Id;
            var fecha = Formato.InicioUtc(Formato.Hoy.AddDays(-dia)).AddHours(9);
            for (var i = azar.Next(2, 5); i > 0; i--)
            {
                List<ItemVenta> items = [];
                decimal total = 0;
                foreach (var v in variantes.OrderBy(_ => azar.Next()).Take(n.Tipo == TipoNegocio.Barrio ? azar.Next(2, 5) : 1))
                {
                    var serial = v.Producto!.UsaSerial
                        ? await db.Seriales.Where(x => x.VarianteId == v.Id && x.Estado == EstadoSerial.Disponible).OrderBy(x => x.Id).Select(x => x.Serial).FirstAsync() : null;
                    var q = v.Producto.Medida != "" ? .5m * azar.Next(1, 3) : n.Tipo == TipoNegocio.Barrio ? azar.Next(1, 4) : 1;
                    items.Add(new(v.Id, q, serial == null ? null : [serial]));
                    total += Dinero.APeso(v.Precio * q);
                }
                var medio = azar.Next(3) == 0 ? MedioPago.Transferencia : MedioPago.Efectivo;
                var venta = await ventas.CobrarAsync(new(Guid.NewGuid(), items, [new(medio, medio == MedioPago.Efectivo ? total + 1000 : total)]), cajero, Rol.Cajero);
                fecha = fecha.AddMinutes(azar.Next(40, 150));
                await db.Ventas.Where(v => v.Id == venta.Id).ExecuteUpdateAsync(x => x.SetProperty(v => v.Fecha, fecha));
                await db.Movimientos.Where(m => m.VentaId == venta.Id).ExecuteUpdateAsync(x => x.SetProperty(m => m.Fecha, fecha));
            }
            var esperado = await caja.EsperadoAsync((await caja.AbiertoAsync(cajero))!);
            await caja.CerrarAsync(cajero, esperado, null);
            await db.Turnos.Where(t => t.Id == turno).ExecuteUpdateAsync(x => x
                .SetProperty(t => t.AbiertoEn, Formato.InicioUtc(Formato.Hoy.AddDays(-dia)).AddHours(8)).SetProperty(t => t.CerradoEn, fecha.AddHours(1)));
        }
        await db.Movimientos.Where(m => m.Tipo == TipoMovimiento.Entrada).ExecuteUpdateAsync(x => x.SetProperty(m => m.Fecha, Formato.InicioUtc(Formato.Hoy.AddDays(-14))));
        await db.Auditorias.ExecuteDeleteAsync();
        await caja.AbrirAsync(cajero, 100_000);
    }

    private static async Task<int> UsuarioAsync(UserManager<Usuario> usuarios, string correo, string nombre)
    {
        if (await usuarios.FindByEmailAsync(correo) is { } u) return u.Id;
        // Sin contraseña: solo se entra con los botones de demostración
        u = new Usuario { UserName = correo, Email = correo, Nombre = nombre, EmailConfirmed = true };
        var r = await usuarios.CreateAsync(u);
        return r.Succeeded ? u.Id : throw new InvalidOperationException(string.Join(" ", r.Errors.Select(e => e.Description)));
    }

    private async Task BorrarAsync()
    {
        using var lista = fabrica.CreateScope();
        var ids = await lista.ServiceProvider.GetRequiredService<TiendaContext>().Negocios.Where(n => n.EsDemo).Select(n => n.Id).ToListAsync();
        foreach (var id in ids)
        {
            using var a = fabrica.CreateScope();
            var db = a.ServiceProvider.GetRequiredService<TiendaContext>();
            a.ServiceProvider.GetRequiredService<NegocioActual>().Usar(await db.Negocios.FirstAsync(n => n.Id == id && n.EsDemo));
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Movimientos.ExecuteDeleteAsync();
            await db.Seriales.ExecuteDeleteAsync();
            await db.Lotes.ExecuteDeleteAsync();
            await db.Devoluciones.ExecuteDeleteAsync();
            await db.Pagos.ExecuteDeleteAsync();
            await db.VentaLineas.ExecuteDeleteAsync();
            await db.Ventas.ExecuteDeleteAsync();
            await db.PedidoLineas.ExecuteDeleteAsync();
            await db.Pedidos.ExecuteDeleteAsync();
            await db.Clientes.ExecuteDeleteAsync();
            await db.MovimientosCaja.ExecuteDeleteAsync();
            await db.Turnos.ExecuteDeleteAsync();
            await db.Variantes.ExecuteDeleteAsync();
            await db.Productos.ExecuteDeleteAsync();
            await db.Categorias.ExecuteDeleteAsync();
            await db.Proveedores.ExecuteDeleteAsync();
            await db.Invitaciones.ExecuteDeleteAsync();
            await db.Auditorias.ExecuteDeleteAsync();
            await db.Membresias.ExecuteDeleteAsync();
            await db.Negocios.Where(n => n.Id == id).ExecuteDeleteAsync();
            await tx.CommitAsync();
        }
    }
}
