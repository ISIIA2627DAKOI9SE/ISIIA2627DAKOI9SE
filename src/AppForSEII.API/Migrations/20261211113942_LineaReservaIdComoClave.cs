using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppForSEII.API.Migrations
{
    /// <inheritdoc />
    public partial class LineaReservaIdComoClave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_LineasReserva",
                table: "LineasReserva");

            // SQL Server no permite convertir una columna existente en IDENTITY,
            // así que se borra y se vuelve a crear la columna Id.
            migrationBuilder.DropColumn(
                name: "Id",
                table: "LineasReserva");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "LineasReserva",
                type: "int",
                nullable: false)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_LineasReserva",
                table: "LineasReserva",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_LineasReserva_ReservaImpresoraId",
                table: "LineasReserva",
                column: "ReservaImpresoraId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_LineasReserva",
                table: "LineasReserva");

            migrationBuilder.DropIndex(
                name: "IX_LineasReserva_ReservaImpresoraId",
                table: "LineasReserva");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "LineasReserva");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "LineasReserva",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_LineasReserva",
                table: "LineasReserva",
                columns: new[] { "ReservaImpresoraId", "Impresora3DId" });
        }
    }
}
