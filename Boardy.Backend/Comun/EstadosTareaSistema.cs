namespace Boardy.Backend.Comun
{
    /// <summary>
    /// Nombres de los 3 estados base con los que nace todo tablero. Son fijos (no se editan ni se borran)
    /// porque el sistema depende de ellos: las listas iniciales de Kanban y "Mis tareas", que excluye
    /// las tareas en "Finalizada".
    /// </summary>
    public static class EstadosTareaSistema
    {
        public const string Pendiente = "Pendiente";
        public const string EnProgreso = "En progreso";
        public const string Finalizada = "Finalizada";

        public static readonly string[] Todos = { Pendiente, EnProgreso, Finalizada };
    }
}
