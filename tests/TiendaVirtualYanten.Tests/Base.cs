using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TiendaVirtualYanten.Data;
using TiendaVirtualYanten.Models;
using TiendaVirtualYanten.Services;

namespace TiendaVirtualYanten.Tests;

/// <summary>Una base SQL Server real para todas las pruebas; se borra al terminar.</summary>
public class BaseReal : IAsyncLifetime
{
    public string Conexion { get; } = $"{Environment.GetEnvironmentVariable("PRUEBAS_CONEXION")
        ?? @"Server=(localdb)\mssqllocaldb;Trusted_Connection=True;MultipleActiveResultSets=true"};Database=PruebasTienda_{Guid.NewGuid():N}";
    public DbContextOptions<TiendaContext> Opciones => new DbContextOptionsBuilder<TiendaContext>().UseSqlServer(Conexion).Options;

    public async Task InitializeAsync()
    {
        await using var db = new TiendaContext(Opciones, new NegocioActual());
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = new TiendaContext(Opciones, new NegocioActual());
        await db.Database.EnsureDeletedAsync();
    }

    /// <summary>Crea un negocio nuevo con su dueño. Cada prueba usa el suyo.</summary>
    public async Task<Sesion> NegocioAsync(Action<Negocio>? ajustar = null)
    {
        await using var s = new Sesion(this, null, 0);
        var u = new Usuario { Nombre = "Prueba", UserName = Guid.NewGuid() + "@example.com" };
        s.Db.Users.Add(u);
        await s.Db.SaveChangesAsync();
        var n = await s.Negocios.CrearAsync(u.Id, "Negocio de prueba", "n-" + Guid.NewGuid().ToString("N")[..12], TipoNegocio.Otro);
        n.Publicado = n.ResponsableIva = n.AceptaDomicilio = true;
        ajustar?.Invoke(n);
        await s.Db.SaveChangesAsync();
        return new Sesion(this, n, u.Id);
    }
}

[CollectionDefinition("base")]
public class ColeccionBase : ICollectionFixture<BaseReal>;

/// <summary>Equivale a una petición: su propio contexto y sus servicios.</summary>
public sealed class Sesion : IAsyncDisposable
{
    private readonly BaseReal _base;
    public TiendaContext Db { get; }
    public NegocioActual Actual { get; } = new();
    public int UsuarioId { get; }
    public InventarioService Inventario { get; }
    public CajaService Caja { get; }
    public VentaService Ventas { get; }
    public PedidoService Pedidos { get; }
    public NegocioService Negocios { get; }
    public ReporteService Reportes { get; }

    public Sesion(BaseReal b, Negocio? n, int usuarioId)
    {
        (_base, UsuarioId) = (b, usuarioId);
        if (n != null) Actual.Usar(n);
        Db = new TiendaContext(b.Opciones, Actual);
        Inventario = new(Db);
        Caja = new(Db);
        Ventas = new(Db, Actual, Inventario, Caja);
        Pedidos = new(Db, Actual, Inventario);
        Negocios = new(Db, Actual, new SinCorreo());
        Reportes = new(Db);
    }

    public Sesion Otra() => new(_base, Actual.Negocio, UsuarioId);

    public async Task<Variante> ProductoAsync(decimal precio = 10_000, decimal stock = 0, decimal costo = 6_000, Action<Producto>? ajustar = null)
    {
        await using var s = Otra();
        var p = new Producto { Nombre = "Producto " + Guid.NewGuid().ToString("N")[..6], CategoriaId = await s.Db.Categorias.Select(c => c.Id).FirstAsync(), Variantes = [new Variante { Precio = precio }] };
        ajustar?.Invoke(p);
        s.Db.Productos.Add(p);
        await s.Db.SaveChangesAsync();
        if (stock > 0) await s.EntrarAsync(p.Variantes[0].Id, stock, costo);
        return p.Variantes[0];
    }

    public Task EntrarAsync(int id, decimal q, decimal costo = 6_000, DateOnly? vence = null, params string[] seriales) =>
        Inventario.RegistrarAsync(new(id, TipoMovimiento.Entrada, q, costo, "", Vence: vence, Seriales: [.. seriales]), UsuarioId);

    public Cobro Cobro(int id, decimal q, decimal efectivo, params string[] seriales) =>
        new(Guid.NewGuid(), [new(id, q, [.. seriales])], [new(MedioPago.Efectivo, efectivo)]);

    public async Task<Venta> VenderAsync(int id, decimal q, decimal efectivo = 10_000_000, params string[] seriales)
    {
        await using var s = Otra();
        return await s.Ventas.CobrarAsync(Cobro(id, q, efectivo, seriales), UsuarioId, Rol.Dueno);
    }

    public DatosPedido Datos(decimal total, Guid? clave = null) =>
        new(clave ?? Guid.NewGuid(), "Cliente", "3000000000", "", false, "", MedioPago.Efectivo, "", total);

    public async Task<Variante> LeerAsync(int id) { await using var s = Otra(); return await s.Inventario.BuscarAsync(id); }

    /// <summary>El historial siempre debe explicar las existencias.</summary>
    public async Task CuadraAsync(int id)
    {
        await using var s = Otra();
        var v = await s.Inventario.BuscarAsync(id);
        Assert.Equal(v.Existencias, await s.Db.Movimientos.Where(m => m.VarianteId == id).SumAsync(m => m.Cantidad));
        if (v.Producto!.UsaLotes) Assert.Equal(v.Existencias, await s.Db.Lotes.Where(l => l.VarianteId == id).SumAsync(l => l.Cantidad));
    }

    public ValueTask DisposeAsync() => Db.DisposeAsync();

    private class SinCorreo : ICorreo { public Task EnviarAsync(string para, string asunto, string texto) => Task.CompletedTask; }
}
