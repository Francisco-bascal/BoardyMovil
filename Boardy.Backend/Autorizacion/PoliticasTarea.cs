namespace Boardy.Backend.Autorizacion
{
    /// <summary>
    /// Nombres de las políticas sobre una tarea concreta. Se evalúan pasando el TareaId (int) como recurso,
    /// porque el permiso depende de la tarea (si el Operario está asignado), no solo del tablero.
    /// </summary>
    public static class PoliticasTarea
    {
        // Cambiar estado, mover y poner/quitar etiquetas: Propietario y Administrador siempre;
        // Operario solo en las tareas que tiene asignadas. Lector nunca.
        public const string TrabajarEnTarea = nameof(TrabajarEnTarea);
    }
}
