using Microsoft.AspNetCore.Authorization;

namespace Boardy.Backend.Autorizacion
{
    /// <summary>
    /// Requisito de autorización "tener alguno de estos roles en el tablero".
    /// Es solo el dato (qué roles sirven); la verificación contra la base la hace RolTableroHandler.
    /// Cada política de PoliticasTablero crea uno con su lista de roles (ver Program.cs).
    /// </summary>
    public class RolTableroRequirement : IAuthorizationRequirement
    {
        // Ej.: new RolTableroRequirement("Propietario", "Administrador") → lo cumple quien tenga cualquiera de los dos.
        public RolTableroRequirement(params string[] rolesPermitidos)
        {
            RolesPermitidos = rolesPermitidos;
        }

        public IReadOnlyCollection<string> RolesPermitidos { get; }
    }
}
