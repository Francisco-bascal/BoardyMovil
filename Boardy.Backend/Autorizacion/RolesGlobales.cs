namespace Boardy.Backend.Autorizacion
{
    /// <summary>
    /// Roles de Identity, válidos en toda la plataforma (no confundir con RolesTablero).
    /// El Administrador global gestiona usuarios y ve el log de errores; NO obtiene permisos
    /// sobre los tableros: para entrar a uno tiene que ser miembro como cualquier usuario.
    /// </summary>
    public static class RolesGlobales
    {
        public const string Administrador = "Administrador";
    }
}
