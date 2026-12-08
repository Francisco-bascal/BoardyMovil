namespace Boardy.Backend.Models
{
    /// <summary>
    /// Miembro del tablero asignado como responsable de una tarea (tabla intermedia Tarea ↔ TableroMiembro).
    /// </summary>
    public class TareaMiembro
    {
        public int TareaMiembroId { get; set; }

        public DateTime FechaAsignacion { get; set; }

        public int TableroMiembroId { get; set; }

        public TableroMiembro TableroMiembro { get; set; } = null!;

        public int TareaId { get; set; }

        public Tarea Tarea { get; set; } = null!;
    }
}
