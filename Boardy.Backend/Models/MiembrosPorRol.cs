namespace Boardy.Backend.Models
{
    /// <summary>
    /// Rol de un miembro en su tablero (tabla intermedia TableroMiembro ↔ RolMiembro). Cada miembro tiene uno solo.
    /// </summary>
    public class MiembrosPorRol
    {
        public int MiembroPorRolId { get; set; }

        public DateTime FechaAsignacion { get; set; }

        public int TableroMiembroId { get; set; }

        public TableroMiembro TableroMiembro { get; set; } = null!;

        public int RolMiembroId { get; set; }

        public RolMiembro RolMiembro { get; set; } = null!;
    }
}
