namespace Boardy.Backend.Models
{
    /// <summary>
    /// Base de las entidades auditadas (Tablero, ListaTarea, Tarea, Comentario): quién y cuándo las creó y
    /// modificó. AppDbContext completa estos campos solo, en cada SaveChanges.
    /// </summary>
    public abstract class AuditableEntity
    {
        public DateTime FechaCreacion { get; set; }

        public string? UsuarioCreacionId { get; set; }

        public DateTime? FechaModificacion { get; set; }

        public string? UsuarioModificacionId { get; set; }
    }
}
