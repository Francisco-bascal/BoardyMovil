namespace Boardy.Backend.Autorizacion
{
    /// <summary>
    /// Nombres de los roles de un miembro dentro de un tablero (tabla RolMiembros).
    /// No confundir con RolesGlobales: estos dan permisos solo dentro de cada tablero.
    /// </summary>
    public static class RolesTablero
    {
        // Dueño del tablero: puede todo, incluido eliminarlo y transferir la propiedad. Hay uno solo por tablero.
        public const string Propietario = "Propietario";

        // Administra el contenido y el equipo del tablero, pero no puede eliminarlo.
        public const string Administrador = "Administrador";

        // Comenta y trabaja en las tareas que tiene asignadas.
        public const string Operario = "Operario";

        // Solo consulta. Es el rol con el que entra quien acepta una invitación.
        public const string Lector = "Lector";
    }
}
