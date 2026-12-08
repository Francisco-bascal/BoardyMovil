using Boardy.Backend.Comun;
using Boardy.Backend.Data;
using Boardy.Backend.DTOs;
using Boardy.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Lógica de negocio de los comentarios de las tareas.
    ///
    /// Reglas que aplica:
    ///   - El autor es siempre el usuario autenticado (no viene del formulario).
    ///   - Solo el autor elimina su comentario, salvo quien puede moderar el tablero (Propietario/Administrador).
    ///   - Comentar y eliminar quedan registrados en la auditoría del tablero.
    /// </summary>
    public class ComentarioService : IComentarioService
    {
        private readonly AppDbContext _context;
        private readonly IAuditoriaService _auditoria;

        public ComentarioService(AppDbContext context, IAuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // Comentarios de la tarea, del más viejo al más nuevo, con el nombre del autor.
        public async Task<IReadOnlyList<ComentarioDto>> ListarPorTareaAsync(int tareaId, CancellationToken cancellationToken = default)
        {
            return await _context.Comentarios
                .AsNoTracking()
                .Where(c => c.TareaId == tareaId)
                .OrderBy(c => c.FechaCreacion)
                .Select(c => new ComentarioDto
                {
                    ComentarioId = c.ComentarioId,
                    Contenido = c.Contenido,
                    FechaCreacion = c.FechaCreacion,
                    UsuarioId = c.UsuarioId,
                    UsuarioNombre = c.Usuario.Nombre + " " + c.Usuario.Apellido
                })
                .ToListAsync(cancellationToken);
        }

        // Tablero al que pertenece el comentario: el controlador lo usa para evaluar el permiso. null si no existe.
        public async Task<int?> ObtenerTableroIdAsync(int comentarioId, CancellationToken cancellationToken = default)
        {
            return await _context.Comentarios
                .AsNoTracking()
                .Where(c => c.ComentarioId == comentarioId)
                .Select(c => (int?)c.Tarea.ListaTarea.TableroId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        // Agrega un comentario del usuario autenticado a la tarea.
        public async Task<ResultadoOperacion<ComentarioDto>> CrearAsync(int tareaId, CrearComentarioDto dto, string usuarioId, CancellationToken cancellationToken = default)
        {
            if (!await _context.Tareas.AnyAsync(t => t.TareaId == tareaId, cancellationToken))
            {
                return ResultadoOperacion<ComentarioDto>.NoExiste("La tarea no existe.");
            }

            var comentario = new Comentario
            {
                TareaId = tareaId,
                UsuarioId = usuarioId,
                Contenido = dto.Contenido.Trim()
            };

            _context.Comentarios.Add(comentario);
            var tarea = await _context.Tareas.Where(t => t.TareaId == tareaId).Select(t => new { t.Titulo, t.ListaTarea.TableroId }).FirstAsync(cancellationToken);
            _auditoria.Registrar(tarea.TableroId, $"Comentó en la tarea \"{tarea.Titulo}\".");
            await _context.SaveChangesAsync(cancellationToken);

            var resultado = await _context.Comentarios
                .AsNoTracking()
                .Where(c => c.ComentarioId == comentario.ComentarioId)
                .Select(c => new ComentarioDto
                {
                    ComentarioId = c.ComentarioId,
                    Contenido = c.Contenido,
                    FechaCreacion = c.FechaCreacion,
                    UsuarioId = c.UsuarioId,
                    UsuarioNombre = c.Usuario.Nombre + " " + c.Usuario.Apellido
                })
                .FirstAsync(cancellationToken);

            return ResultadoOperacion<ComentarioDto>.Exitoso(resultado, "Comentario agregado correctamente.");
        }

        // Elimina un comentario. puedeModerar lo calcula el controlador con la política AdministrarTablero.
        public async Task<ResultadoOperacion> EliminarAsync(int comentarioId, string usuarioId, bool puedeModerar, CancellationToken cancellationToken = default)
        {
            var comentario = await _context.Comentarios.FirstOrDefaultAsync(c => c.ComentarioId == comentarioId, cancellationToken);

            if (comentario is null)
            {
                return ResultadoOperacion.NoExiste("El comentario no existe.");
            }

            // Regla de autoría: solo elimina el autor o quien puede moderar el tablero.
            if (comentario.UsuarioId != usuarioId && !puedeModerar)
            {
                return ResultadoOperacion.Prohibido("Solo el autor puede eliminar el comentario.");
            }

            _context.Comentarios.Remove(comentario);
            var tarea = await _context.Tareas.Where(t => t.TareaId == comentario.TareaId).Select(t => new { t.Titulo, t.ListaTarea.TableroId }).FirstAsync(cancellationToken);
            _auditoria.Registrar(tarea.TableroId, $"Eliminó un comentario de la tarea \"{tarea.Titulo}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Comentario eliminado correctamente.");
        }
    }
}
