using System.ComponentModel.DataAnnotations;

namespace Boardy.Backend.Models
{
    /// <summary>
    /// Lista (columna) de un tablero. En un tablero Kanban cada lista representa un estado; en uno libre, no tiene estado.
    /// </summary>
    public class ListaTarea : AuditableEntity
    {
        public int ListaTareaId { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [Display(Name = "Nombre")]
        [StringLength(150, ErrorMessage = "El {0} no puede superar los {1} caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Display(Name = "Descripción")]
        [StringLength(1000, ErrorMessage = "El {0} no puede superar los {1} caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        // Posición de la lista dentro del tablero (1, 2, 3...). Se renumera al reordenar.
        [Display(Name = "Orden")]
        public int Orden { get; set; }

        // Estado de las tareas de la lista. Solo se usa en tableros Kanban.
        public int? EstadoTareaId { get; set; }

        public EstadoTarea? EstadoTarea { get; set; }

        public int TableroId { get; set; }

        public Tablero Tablero { get; set; } = null!;

        public ICollection<Tarea> Tareas { get; set; } = new List<Tarea>();
    }
}
