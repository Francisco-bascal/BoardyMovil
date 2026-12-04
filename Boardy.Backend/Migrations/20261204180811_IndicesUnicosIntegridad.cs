using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Boardy.Backend.Migrations
{
    /// <inheritdoc />
    public partial class IndicesUnicosIntegridad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ListaTareas_TableroId",
                table: "ListaTareas");

            migrationBuilder.DropIndex(
                name: "IX_InvitacionTableros_TableroId",
                table: "InvitacionTableros");

            migrationBuilder.CreateIndex(
                name: "IX_ListaTareas_TableroId_EstadoTareaId",
                table: "ListaTareas",
                columns: new[] { "TableroId", "EstadoTareaId" },
                unique: true,
                filter: "[EstadoTareaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionTableros_TableroId_UsuarioInvitadoId",
                table: "InvitacionTableros",
                columns: new[] { "TableroId", "UsuarioInvitadoId" },
                unique: true,
                filter: "[Estado] = 'Pendiente'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ListaTareas_TableroId_EstadoTareaId",
                table: "ListaTareas");

            migrationBuilder.DropIndex(
                name: "IX_InvitacionTableros_TableroId_UsuarioInvitadoId",
                table: "InvitacionTableros");

            migrationBuilder.CreateIndex(
                name: "IX_ListaTareas_TableroId",
                table: "ListaTareas",
                column: "TableroId");

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionTableros_TableroId",
                table: "InvitacionTableros",
                column: "TableroId");
        }
    }
}
