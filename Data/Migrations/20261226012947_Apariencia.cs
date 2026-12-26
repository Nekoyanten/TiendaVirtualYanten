using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiendaVirtualYanten.Data.Migrations
{
    /// <inheritdoc />
    public partial class Apariencia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Anuncio",
                table: "Negocios",
                type: "nvarchar(140)",
                maxLength: 140,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ColorAcento",
                table: "Negocios",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ColorFondo",
                table: "Negocios",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Esquinas",
                table: "Negocios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "suaves");

            migrationBuilder.AddColumn<string>(
                name: "Facebook",
                table: "Negocios",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Fuente",
                table: "Negocios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "clasica");

            migrationBuilder.AddColumn<string>(
                name: "Instagram",
                table: "Negocios",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PortadaUrl",
                table: "Negocios",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Vista",
                table: "Negocios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "lista");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Anuncio",
                table: "Negocios");

            migrationBuilder.DropColumn(
                name: "ColorAcento",
                table: "Negocios");

            migrationBuilder.DropColumn(
                name: "ColorFondo",
                table: "Negocios");

            migrationBuilder.DropColumn(
                name: "Esquinas",
                table: "Negocios");

            migrationBuilder.DropColumn(
                name: "Facebook",
                table: "Negocios");

            migrationBuilder.DropColumn(
                name: "Fuente",
                table: "Negocios");

            migrationBuilder.DropColumn(
                name: "Instagram",
                table: "Negocios");

            migrationBuilder.DropColumn(
                name: "PortadaUrl",
                table: "Negocios");

            migrationBuilder.DropColumn(
                name: "Vista",
                table: "Negocios");
        }
    }
}
