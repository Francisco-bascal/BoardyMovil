using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Boardy.Backend.Models
{
    /// <summary>
    /// Usuario de la plataforma. Extiende IdentityUser (Id, Email, PasswordHash, etc.) con los datos propios del sistema.
    /// </summary>
    public class Usuario : IdentityUser
    {
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [Display(Name = "Nombre")]
        [StringLength(50, ErrorMessage = "El {0} no puede superar los {1} caracteres.")]
        public string Nombre { get; set; } = null!;

        [Required(ErrorMessage = "El apellido es obligatorio")]
        [Display(Name = "Apellido")]
        [StringLength(50, ErrorMessage = "El {0} no puede superar los {1} caracteres.")]
        public string Apellido { get; set; } = null!;

        [Display(Name = "Fecha de registro")]
        public DateTime FechaRegistro { get; set; }

        // true = activo. Un administrador puede desactivarlo: no puede iniciar sesión y sus tokens dejan de valer.
        // También queda en false cuando el usuario elimina su cuenta (se anonimiza, no se borra la fila).
        [Display(Name = "Estado")]
        public bool Estado { get; set; } = true;

        // Ruta pública de la foto de perfil, por ejemplo /uploads/abc.png.
        public string? FotoPerfil { get; set; }

        // Propiedades de navegación: relaciones que EF Core resuelve con joins (configuradas en AppDbContext).
        public ICollection<Tablero> TablerosPropios { get; set; } = new List<Tablero>();

        public ICollection<TableroMiembro> TablerosMiembro { get; set; } = new List<TableroMiembro>();

        public ICollection<InvitacionTablero> InvitacionesEnviadas { get; set; } = new List<InvitacionTablero>();

        public ICollection<InvitacionTablero> InvitacionesRecibidas { get; set; } = new List<InvitacionTablero>();

        public ICollection<Comentario> Comentarios { get; set; } = new List<Comentario>();
    }
}
