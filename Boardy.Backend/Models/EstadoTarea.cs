namespace Boardy.Backend.Models
{
    /// <summary>
    /// Estado de tarea propio de un tablero. Todo tablero nace con 3 estados base (fijos) y puede agregar los suyos.
    /// </summary>
    public class EstadoTarea
    {
        public int EstadoTareaId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        // Estado creado con el tablero (Pendiente, En progreso, Finalizada): no se edita ni elimina.
        public bool EsBase { get; set; }

        public int TableroId { get; set; }

        public Tablero Tablero { get; set; } = null!;

        public ICollection<Tarea> Tareas { get; set; } = new List<Tarea>();

        public ICollection<ListaTarea> Listas { get; set; } = new List<ListaTarea>();
    }
}
