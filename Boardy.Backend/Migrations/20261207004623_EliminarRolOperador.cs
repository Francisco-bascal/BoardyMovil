using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Boardy.Backend.Migrations
{
    /// <inheritdoc />
    public partial class EliminarRolOperador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El rol global "Operador" se sembraba pero el sistema nunca lo usó.
            migrationBuilder.Sql(@"DELETE ur FROM AspNetUserRoles ur JOIN AspNetRoles r ON r.Id = ur.RoleId WHERE r.Name = 'Operador';
DELETE FROM AspNetRoles WHERE Name = 'Operador';");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
