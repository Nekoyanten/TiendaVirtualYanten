using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiendaVirtualYanten.Data.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    EsAdminPlataforma = table.Column<bool>(type: "bit", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Negocios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Enlace = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Lema = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Publicado = table.Column<bool>(type: "bit", nullable: false),
                    Suspendido = table.Column<bool>(type: "bit", nullable: false),
                    EsDemo = table.Column<bool>(type: "bit", nullable: false),
                    UsaVariantes = table.Column<bool>(type: "bit", nullable: false),
                    UsaCodigos = table.Column<bool>(type: "bit", nullable: false),
                    UsaMedida = table.Column<bool>(type: "bit", nullable: false),
                    UsaVencimientos = table.Column<bool>(type: "bit", nullable: false),
                    UsaSeriales = table.Column<bool>(type: "bit", nullable: false),
                    UsaGarantia = table.Column<bool>(type: "bit", nullable: false),
                    Acento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TemaClaro = table.Column<bool>(type: "bit", nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Horario = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    WhatsApp = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    AceptaRecoger = table.Column<bool>(type: "bit", nullable: false),
                    AceptaDomicilio = table.Column<bool>(type: "bit", nullable: false),
                    TarifaDomicilio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PedidoMinimo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AceptaEfectivo = table.Column<bool>(type: "bit", nullable: false),
                    AceptaTarjeta = table.Column<bool>(type: "bit", nullable: false),
                    AceptaTransferencia = table.Column<bool>(type: "bit", nullable: false),
                    DatosTransferencia = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    HorasVencePedido = table.Column<int>(type: "int", nullable: false),
                    DescuentoMaxCajero = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PersonaJuridica = table.Column<bool>(type: "bit", nullable: false),
                    TipoDocumento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Documento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    RazonSocial = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ResponsableIva = table.Column<bool>(type: "bit", nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Municipio = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    UltimaVenta = table.Column<int>(type: "int", nullable: false),
                    UltimoPedido = table.Column<int>(type: "int", nullable: false),
                    UltimaDevolucion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Negocios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Auditorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Accion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Auditorias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Auditorias_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Auditorias_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Categorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categorias", x => x.Id);
                    table.UniqueConstraint("AK_Categorias_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.ForeignKey(
                        name: "FK_Categorias_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Clientes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Nombre = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Celular = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TipoDocumento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Documento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Municipio = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    AutorizoDatosEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.Id);
                    table.UniqueConstraint("AK_Clientes_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.ForeignKey(
                        name: "FK_Clientes_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Invitaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Correo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Rol = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    VenceEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsadaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invitaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Invitaciones_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Membresias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Rol = table.Column<int>(type: "int", nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Membresias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Membresias_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Membresias_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Proveedores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Documento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proveedores", x => x.Id);
                    table.UniqueConstraint("AK_Proveedores_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.ForeignKey(
                        name: "FK_Proveedores_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Turnos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Base = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AbiertoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CerradoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Esperado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Contado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    MotivoDiferencia = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Turnos", x => x.Id);
                    table.UniqueConstraint("AK_Turnos_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.ForeignKey(
                        name: "FK_Turnos_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Turnos_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Productos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false),
                    ImagenUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Impuesto = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Medida = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Paso = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UsaLotes = table.Column<bool>(type: "bit", nullable: false),
                    UsaSerial = table.Column<bool>(type: "bit", nullable: false),
                    GarantiaMeses = table.Column<int>(type: "int", nullable: false),
                    Opcion1 = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Opcion2 = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Productos", x => x.Id);
                    table.UniqueConstraint("AK_Productos_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.ForeignKey(
                        name: "FK_Productos_Categorias_NegocioId_CategoriaId",
                        columns: x => new { x.NegocioId, x.CategoriaId },
                        principalTable: "Categorias",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Productos_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Pedidos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Clave = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VenceEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    Pagado = table.Column<bool>(type: "bit", nullable: false),
                    MotivoCancelacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    Medio = table.Column<int>(type: "int", nullable: false),
                    EsDomicilio = table.Column<bool>(type: "bit", nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Nota = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Domicilio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pedidos", x => x.Id);
                    table.UniqueConstraint("AK_Pedidos_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.ForeignKey(
                        name: "FK_Pedidos_Clientes_NegocioId_ClienteId",
                        columns: x => new { x.NegocioId, x.ClienteId },
                        principalTable: "Clientes",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Pedidos_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosCaja",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TurnoId = table.Column<int>(type: "int", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosCaja", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosCaja_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosCaja_Turnos_NegocioId_TurnoId",
                        columns: x => new { x.NegocioId, x.TurnoId },
                        principalTable: "Turnos",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Variantes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    Valor1 = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Valor2 = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    StockMinimo = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    Existencias = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Reservado = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Costo = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Variantes", x => x.Id);
                    table.UniqueConstraint("AK_Variantes_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.CheckConstraint("CK_Variantes_Stock", "[Existencias] >= 0 AND [Reservado] >= 0 AND [Reservado] <= [Existencias]");
                    table.ForeignKey(
                        name: "FK_Variantes_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Variantes_Productos_NegocioId_ProductoId",
                        columns: x => new { x.NegocioId, x.ProductoId },
                        principalTable: "Productos",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Ventas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Clave = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    TurnoId = table.Column<int>(type: "int", nullable: true),
                    ClienteId = table.Column<int>(type: "int", nullable: true),
                    PedidoId = table.Column<int>(type: "int", nullable: true),
                    Base = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Impuestos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Domicilio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DomicilioDevuelto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Redondeo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Anulada = table.Column<bool>(type: "bit", nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ventas", x => x.Id);
                    table.UniqueConstraint("AK_Ventas_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.ForeignKey(
                        name: "FK_Ventas_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Clientes_NegocioId_ClienteId",
                        columns: x => new { x.NegocioId, x.ClienteId },
                        principalTable: "Clientes",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Pedidos_NegocioId_PedidoId",
                        columns: x => new { x.NegocioId, x.PedidoId },
                        principalTable: "Pedidos",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ventas_Turnos_NegocioId_TurnoId",
                        columns: x => new { x.NegocioId, x.TurnoId },
                        principalTable: "Turnos",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Lotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VarianteId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Vence = table.Column<DateOnly>(type: "date", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lotes", x => x.Id);
                    table.UniqueConstraint("AK_Lotes_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.CheckConstraint("CK_Lotes_Cantidad", "[Cantidad] >= 0");
                    table.ForeignKey(
                        name: "FK_Lotes_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lotes_Variantes_NegocioId_VarianteId",
                        columns: x => new { x.NegocioId, x.VarianteId },
                        principalTable: "Variantes",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PedidoLineas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoId = table.Column<int>(type: "int", nullable: false),
                    VarianteId = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Medida = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidoLineas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PedidoLineas_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PedidoLineas_Pedidos_NegocioId_PedidoId",
                        columns: x => new { x.NegocioId, x.PedidoId },
                        principalTable: "Pedidos",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PedidoLineas_Variantes_NegocioId_VarianteId",
                        columns: x => new { x.NegocioId, x.VarianteId },
                        principalTable: "Variantes",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Devoluciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    VentaId = table.Column<int>(type: "int", nullable: false),
                    TurnoId = table.Column<int>(type: "int", nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    EsAnulacion = table.Column<bool>(type: "bit", nullable: false),
                    Efectivo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OtrosMedios = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Base = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Costo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Devoluciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Devoluciones_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Devoluciones_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Devoluciones_Turnos_NegocioId_TurnoId",
                        columns: x => new { x.NegocioId, x.TurnoId },
                        principalTable: "Turnos",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Devoluciones_Ventas_NegocioId_VentaId",
                        columns: x => new { x.NegocioId, x.VentaId },
                        principalTable: "Ventas",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Pagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VentaId = table.Column<int>(type: "int", nullable: false),
                    Medio = table.Column<int>(type: "int", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Recibido = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pagos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pagos_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Pagos_Ventas_NegocioId_VentaId",
                        columns: x => new { x.NegocioId, x.VentaId },
                        principalTable: "Ventas",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VentaLineas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VentaId = table.Column<int>(type: "int", nullable: false),
                    VarianteId = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Medida = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Costo = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Impuesto = table.Column<int>(type: "int", nullable: false),
                    Tarifa = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    Base = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorImpuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GarantiaMeses = table.Column<int>(type: "int", nullable: false),
                    CantidadDevuelta = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    TotalDevuelto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentaLineas", x => x.Id);
                    table.UniqueConstraint("AK_VentaLineas_NegocioId_Id", x => new { x.NegocioId, x.Id });
                    table.CheckConstraint("CK_VentaLineas_Devuelta", "[CantidadDevuelta] <= [Cantidad]");
                    table.ForeignKey(
                        name: "FK_VentaLineas_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentaLineas_Variantes_NegocioId_VarianteId",
                        columns: x => new { x.NegocioId, x.VarianteId },
                        principalTable: "Variantes",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentaLineas_Ventas_NegocioId_VentaId",
                        columns: x => new { x.NegocioId, x.VentaId },
                        principalTable: "Ventas",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Movimientos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VarianteId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Costo = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: true),
                    LoteId = table.Column<int>(type: "int", nullable: true),
                    VentaId = table.Column<int>(type: "int", nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Movimientos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Movimientos_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Movimientos_Lotes_NegocioId_LoteId",
                        columns: x => new { x.NegocioId, x.LoteId },
                        principalTable: "Lotes",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Movimientos_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Movimientos_Proveedores_NegocioId_ProveedorId",
                        columns: x => new { x.NegocioId, x.ProveedorId },
                        principalTable: "Proveedores",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Movimientos_Variantes_NegocioId_VarianteId",
                        columns: x => new { x.NegocioId, x.VarianteId },
                        principalTable: "Variantes",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Movimientos_Ventas_NegocioId_VentaId",
                        columns: x => new { x.NegocioId, x.VentaId },
                        principalTable: "Ventas",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Seriales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VarianteId = table.Column<int>(type: "int", nullable: false),
                    Serial = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    VentaLineaId = table.Column<int>(type: "int", nullable: true),
                    NegocioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Seriales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Seriales_Negocios_NegocioId",
                        column: x => x.NegocioId,
                        principalTable: "Negocios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Seriales_Variantes_NegocioId_VarianteId",
                        columns: x => new { x.NegocioId, x.VarianteId },
                        principalTable: "Variantes",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Seriales_VentaLineas_NegocioId_VentaLineaId",
                        columns: x => new { x.NegocioId, x.VentaLineaId },
                        principalTable: "VentaLineas",
                        principalColumns: new[] { "NegocioId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Auditorias_NegocioId",
                table: "Auditorias",
                column: "NegocioId");

            migrationBuilder.CreateIndex(
                name: "IX_Auditorias_UsuarioId",
                table: "Auditorias",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_NegocioId_Nombre",
                table: "Categorias",
                columns: new[] { "NegocioId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Devoluciones_NegocioId_Numero",
                table: "Devoluciones",
                columns: new[] { "NegocioId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Devoluciones_NegocioId_TurnoId",
                table: "Devoluciones",
                columns: new[] { "NegocioId", "TurnoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Devoluciones_NegocioId_VentaId",
                table: "Devoluciones",
                columns: new[] { "NegocioId", "VentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Devoluciones_UsuarioId",
                table: "Devoluciones",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Invitaciones_NegocioId",
                table: "Invitaciones",
                column: "NegocioId");

            migrationBuilder.CreateIndex(
                name: "IX_Invitaciones_TokenHash",
                table: "Invitaciones",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_NegocioId_VarianteId_Codigo_Vence",
                table: "Lotes",
                columns: new[] { "NegocioId", "VarianteId", "Codigo", "Vence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Membresias_NegocioId_UsuarioId",
                table: "Membresias",
                columns: new[] { "NegocioId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Membresias_UsuarioId",
                table: "Membresias",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Movimientos_NegocioId_Fecha",
                table: "Movimientos",
                columns: new[] { "NegocioId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Movimientos_NegocioId_LoteId",
                table: "Movimientos",
                columns: new[] { "NegocioId", "LoteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Movimientos_NegocioId_ProveedorId",
                table: "Movimientos",
                columns: new[] { "NegocioId", "ProveedorId" });

            migrationBuilder.CreateIndex(
                name: "IX_Movimientos_NegocioId_VarianteId",
                table: "Movimientos",
                columns: new[] { "NegocioId", "VarianteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Movimientos_NegocioId_VentaId",
                table: "Movimientos",
                columns: new[] { "NegocioId", "VentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Movimientos_UsuarioId",
                table: "Movimientos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosCaja_NegocioId_TurnoId",
                table: "MovimientosCaja",
                columns: new[] { "NegocioId", "TurnoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Negocios_Enlace",
                table: "Negocios",
                column: "Enlace",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_NegocioId_VentaId",
                table: "Pagos",
                columns: new[] { "NegocioId", "VentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoLineas_NegocioId_PedidoId",
                table: "PedidoLineas",
                columns: new[] { "NegocioId", "PedidoId" });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoLineas_NegocioId_VarianteId",
                table: "PedidoLineas",
                columns: new[] { "NegocioId", "VarianteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_Codigo",
                table: "Pedidos",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_Estado_VenceEn",
                table: "Pedidos",
                columns: new[] { "Estado", "VenceEn" });

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_NegocioId_Clave",
                table: "Pedidos",
                columns: new[] { "NegocioId", "Clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_NegocioId_ClienteId",
                table: "Pedidos",
                columns: new[] { "NegocioId", "ClienteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_NegocioId_Numero",
                table: "Pedidos",
                columns: new[] { "NegocioId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Productos_NegocioId_CategoriaId",
                table: "Productos",
                columns: new[] { "NegocioId", "CategoriaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Seriales_NegocioId_VarianteId_Serial",
                table: "Seriales",
                columns: new[] { "NegocioId", "VarianteId", "Serial" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Seriales_NegocioId_VentaLineaId",
                table: "Seriales",
                columns: new[] { "NegocioId", "VentaLineaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Turnos_NegocioId_UsuarioId",
                table: "Turnos",
                columns: new[] { "NegocioId", "UsuarioId" },
                unique: true,
                filter: "[CerradoEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Turnos_UsuarioId",
                table: "Turnos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Variantes_NegocioId_Codigo",
                table: "Variantes",
                columns: new[] { "NegocioId", "Codigo" },
                unique: true,
                filter: "[Codigo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Variantes_NegocioId_ProductoId",
                table: "Variantes",
                columns: new[] { "NegocioId", "ProductoId" });

            migrationBuilder.CreateIndex(
                name: "IX_VentaLineas_NegocioId_VarianteId",
                table: "VentaLineas",
                columns: new[] { "NegocioId", "VarianteId" });

            migrationBuilder.CreateIndex(
                name: "IX_VentaLineas_NegocioId_VentaId",
                table: "VentaLineas",
                columns: new[] { "NegocioId", "VentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_Codigo",
                table: "Ventas",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_NegocioId_Clave",
                table: "Ventas",
                columns: new[] { "NegocioId", "Clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_NegocioId_ClienteId",
                table: "Ventas",
                columns: new[] { "NegocioId", "ClienteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_NegocioId_Fecha",
                table: "Ventas",
                columns: new[] { "NegocioId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_NegocioId_Numero",
                table: "Ventas",
                columns: new[] { "NegocioId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_NegocioId_PedidoId",
                table: "Ventas",
                columns: new[] { "NegocioId", "PedidoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_NegocioId_TurnoId",
                table: "Ventas",
                columns: new[] { "NegocioId", "TurnoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_UsuarioId",
                table: "Ventas",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Auditorias");

            migrationBuilder.DropTable(
                name: "Devoluciones");

            migrationBuilder.DropTable(
                name: "Invitaciones");

            migrationBuilder.DropTable(
                name: "Membresias");

            migrationBuilder.DropTable(
                name: "Movimientos");

            migrationBuilder.DropTable(
                name: "MovimientosCaja");

            migrationBuilder.DropTable(
                name: "Pagos");

            migrationBuilder.DropTable(
                name: "PedidoLineas");

            migrationBuilder.DropTable(
                name: "Seriales");

            migrationBuilder.DropTable(
                name: "Lotes");

            migrationBuilder.DropTable(
                name: "Proveedores");

            migrationBuilder.DropTable(
                name: "VentaLineas");

            migrationBuilder.DropTable(
                name: "Variantes");

            migrationBuilder.DropTable(
                name: "Ventas");

            migrationBuilder.DropTable(
                name: "Productos");

            migrationBuilder.DropTable(
                name: "Pedidos");

            migrationBuilder.DropTable(
                name: "Turnos");

            migrationBuilder.DropTable(
                name: "Categorias");

            migrationBuilder.DropTable(
                name: "Clientes");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Negocios");
        }
    }
}
