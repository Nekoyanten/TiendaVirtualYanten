using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Data;

public class TiendaContext : IdentityUserContext<Usuario, int>
{
    private readonly NegocioActual _negocio;

    public TiendaContext(DbContextOptions<TiendaContext> opciones, NegocioActual negocio) : base(opciones)
    {
        _negocio = negocio;
        ChangeTracker.Tracking += AsignarNegocio;
    }

    /// <summary>EF lo lee en cada consulta: es el filtro de todas las tablas de negocio.</summary>
    public int NegocioId => _negocio.Id;

    public DbSet<Negocio> Negocios => Set<Negocio>();
    public DbSet<Membresia> Membresias => Set<Membresia>();
    public DbSet<Invitacion> Invitaciones => Set<Invitacion>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Variante> Variantes => Set<Variante>();
    public DbSet<Lote> Lotes => Set<Lote>();
    public DbSet<UnidadSerial> Seriales => Set<UnidadSerial>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();
    public DbSet<Turno> Turnos => Set<Turno>();
    public DbSet<MovimientoCaja> MovimientosCaja => Set<MovimientoCaja>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<VentaLinea> VentaLineas => Set<VentaLinea>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<Devolucion> Devoluciones => Set<Devolucion>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<PedidoLinea> PedidoLineas => Set<PedidoLinea>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<decimal>().HavePrecision(18, 2);
        c.Properties<string>().HaveMaxLength(300);
    }

    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);

        m.Entity<Negocio>().HasIndex(n => n.Enlace).IsUnique();
        m.Entity<Negocio>().Property(n => n.Enlace).HasMaxLength(40);
        m.Entity<Negocio>(e =>
        {
            e.Property(n => n.ColorFondo).HasMaxLength(7);
            e.Property(n => n.ColorAcento).HasMaxLength(7);
            e.Property(n => n.Fuente).HasMaxLength(20).HasDefaultValue("clasica");
            e.Property(n => n.Esquinas).HasMaxLength(20).HasDefaultValue("suaves");
            e.Property(n => n.Vista).HasMaxLength(20).HasDefaultValue("lista");
            e.Property(n => n.Anuncio).HasMaxLength(140);
            e.Property(n => n.Instagram).HasMaxLength(30);
            e.Property(n => n.Facebook).HasMaxLength(50);
        });
        m.Entity<Membresia>().HasIndex(x => new { x.NegocioId, x.UsuarioId }).IsUnique();
        m.Entity<Invitacion>().HasIndex(x => x.TokenHash).IsUnique();
        m.Entity<Categoria>().HasIndex(x => new { x.NegocioId, x.Nombre }).IsUnique();
        m.Entity<Auditoria>().Property(x => x.Detalle).HasMaxLength(1000);
        m.Entity<Producto>().Property(x => x.Descripcion).HasMaxLength(1000);
        m.Entity<Producto>().Property(x => x.Paso).HasPrecision(18, 3);

        m.Entity<Variante>(e =>
        {
            e.HasIndex(x => new { x.NegocioId, x.Codigo }).IsUnique().HasFilter("[Codigo] IS NOT NULL");
            e.Property(x => x.Existencias).HasPrecision(18, 3);
            e.Property(x => x.Reservado).HasPrecision(18, 3);
            e.Property(x => x.StockMinimo).HasPrecision(18, 3);
            e.Property(x => x.Costo).HasPrecision(18, 4);
            e.ToTable(t => t.HasCheckConstraint("CK_Variantes_Stock",
                "[Existencias] >= 0 AND [Reservado] >= 0 AND [Reservado] <= [Existencias]"));
        });
        m.Entity<Lote>(e =>
        {
            e.HasIndex(x => new { x.NegocioId, x.VarianteId, x.Codigo, x.Vence }).IsUnique();
            e.Property(x => x.Cantidad).HasPrecision(18, 3);
            e.ToTable(t => t.HasCheckConstraint("CK_Lotes_Cantidad", "[Cantidad] >= 0"));
        });
        m.Entity<UnidadSerial>().HasIndex(x => new { x.NegocioId, x.VarianteId, x.Serial }).IsUnique();
        m.Entity<Movimiento>(e =>
        {
            e.Property(x => x.Cantidad).HasPrecision(18, 3);
            e.Property(x => x.Costo).HasPrecision(18, 4);
            e.HasIndex(x => new { x.NegocioId, x.Fecha });
        });
        m.Entity<Turno>().HasIndex(x => new { x.NegocioId, x.UsuarioId }).IsUnique().HasFilter("[CerradoEn] IS NULL");
        m.Entity<Venta>(e =>
        {
            e.HasIndex(x => new { x.NegocioId, x.Numero }).IsUnique();
            e.HasIndex(x => new { x.NegocioId, x.Clave }).IsUnique();
            e.HasIndex(x => new { x.NegocioId, x.Fecha });
            e.HasIndex(x => x.Codigo).IsUnique();
        });
        m.Entity<VentaLinea>(e =>
        {
            e.Property(x => x.Cantidad).HasPrecision(18, 3);
            e.Property(x => x.CantidadDevuelta).HasPrecision(18, 3);
            e.Property(x => x.Costo).HasPrecision(18, 4);
            e.Property(x => x.Tarifa).HasPrecision(5, 4);
            e.ToTable(t => t.HasCheckConstraint("CK_VentaLineas_Devuelta", "[CantidadDevuelta] <= [Cantidad]"));
        });
        m.Entity<Devolucion>().HasIndex(x => new { x.NegocioId, x.Numero }).IsUnique();
        m.Entity<Pedido>(e =>
        {
            e.HasIndex(x => new { x.NegocioId, x.Numero }).IsUnique();
            e.HasIndex(x => new { x.NegocioId, x.Clave }).IsUnique();
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => new { x.Estado, x.VenceEn });
        });
        m.Entity<PedidoLinea>().Property(x => x.Cantidad).HasPrecision(18, 3);

        var filtrar = typeof(TiendaContext).GetMethod(nameof(Filtrar),
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        foreach (var tipo in m.Model.GetEntityTypes().Where(EsDeNegocio).ToList())
        {
            filtrar.MakeGenericMethod(tipo.ClrType).Invoke(this, [m]);
            IncluirNegocioEnRelaciones(tipo);
        }
    }

    private static bool EsDeNegocio(IReadOnlyEntityType t) => typeof(EntidadNegocio).IsAssignableFrom(t.ClrType);

    private void Filtrar<T>(ModelBuilder m) where T : EntidadNegocio
    {
        m.Entity<T>().HasQueryFilter(x => x.NegocioId == NegocioId);
        // Membresia ya declara esta relación con su propiedad Negocio
        if (typeof(T) != typeof(Membresia)) m.Entity<T>().HasOne<Negocio>().WithMany().HasForeignKey(x => x.NegocioId).OnDelete(DeleteBehavior.Restrict);
    }

    /// <summary>
    /// Cada clave foránea entre tablas de negocio pasa a ser (NegocioId, XId).
    /// Así la propia base impide relacionar datos de dos negocios.
    /// </summary>
    private static void IncluirNegocioEnRelaciones(IMutableEntityType tipo)
    {
        foreach (var fk in tipo.GetForeignKeys().ToList())
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
            if (!EsDeNegocio(fk.PrincipalEntityType) || fk.Properties.Count > 1) continue;
            var principal = fk.PrincipalEntityType;
            var columnas = new[] { principal.FindProperty("NegocioId")!, principal.FindProperty("Id")! };
            var clave = principal.FindKey(columnas) ?? principal.AddKey(columnas);
            fk.SetProperties([tipo.FindProperty("NegocioId")!, fk.Properties[0]], clave);
        }
    }

    private void AsignarNegocio(object? sender, EntityTrackingEventArgs e)
    {
        if (!e.FromQuery && e.State == EntityState.Added && e.Entry.Entity is EntidadNegocio { NegocioId: 0 })
            // Por la entrada y no por el objeto: así EF sabe que el valor ya está definido
            e.Entry.Property(nameof(EntidadNegocio.NegocioId)).CurrentValue = NegocioId;
    }

    public override Task<int> SaveChangesAsync(bool aceptar, CancellationToken ct = default)
    {
        Proteger();
        return base.SaveChangesAsync(aceptar, ct);
    }

    public override int SaveChanges(bool aceptar)
    {
        Proteger();
        return base.SaveChanges(aceptar);
    }

    private void Proteger()
    {
        foreach (var e in ChangeTracker.Entries<EntidadNegocio>())
        {
            if (e.State is EntityState.Unchanged or EntityState.Detached) continue;
            if (e.Entity.NegocioId != NegocioId || NegocioId == 0)
                throw new InvalidOperationException("Se intentó guardar un dato de otro negocio.");
            if (e.Entity is Movimiento && e.State != EntityState.Added)
                throw new InvalidOperationException("El historial de inventario no se modifica.");
        }
    }
}
