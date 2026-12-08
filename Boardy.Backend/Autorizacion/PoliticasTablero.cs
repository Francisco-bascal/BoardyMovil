namespace Boardy.Backend.Autorizacion
{
    /// <summary>
    /// Nombres de las políticas de autorización por tablero. Se evalúan con IAuthorizationService pasando
    /// el TableroId (int) como recurso. Qué roles cumple cada una se define en Program.cs.
    /// Cada política incluye a los roles de mayor jerarquía (Propietario ⊃ Administrador ⊃ Operario ⊃ Lector).
    /// </summary>
    public static class PoliticasTablero
    {
        // Cualquier miembro (Lector o superior): ver el tablero, sus listas, tareas, miembros, etiquetas y estados.
        public const string VerTablero = nameof(VerTablero);

        // Operario o superior: comentar tareas (y borrar los comentarios propios).
        public const string ColaborarEnTablero = nameof(ColaborarEnTablero);

        // Administrador o superior: editar el tablero; ABM de listas, tareas, etiquetas y estados;
        // asignar responsables; gestionar miembros e invitaciones; ver la auditoría; moderar comentarios.
        public const string AdministrarTablero = nameof(AdministrarTablero);

        // Solo el Propietario: eliminar el tablero y transferir la propiedad.
        public const string GestionarTablero = nameof(GestionarTablero);
    }
}
