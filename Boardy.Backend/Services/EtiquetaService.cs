using Boardy.Backend.Comun;
using Boardy.Backend.Data;
using Boardy.Backend.DTOs;
using Boardy.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Lógica de negocio de las etiquetas de un tablero y de su asignación a tareas.
    ///
    /// Reglas que aplica:
    ///   - Nombre único dentro del tablero (también lo garantiza un índice único).
    ///   - No se elimina una etiqueta que está puesta en alguna tarea.
    ///   - Una etiqueta solo se pone en tareas de su mismo tablero, y una sola vez por tarea.
    ///   - Toda acción queda registrada en la auditoría del tablero.
    /// </summary>
    public class EtiquetaService : IEtiquetaService
    {
        private readonly AppDbContext _context;
        private readonly IAuditoriaService _auditoria;

        public EtiquetaService(AppDbContext context, IAuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // Etiquetas del tablero por nombre, con cuántas tareas usan cada una.
        public async Task<IReadOnlyList<EtiquetaDto>> ListarAsync(int tableroId, CancellationToken cancellationToken = default)
        {
            return await _context.Etiquetas
                .AsNoTracking()
                .Where(e => e.TableroId == tableroId)
                .OrderBy(e => e.Nombre)
                .Select(e => new EtiquetaDto
                {
                    EtiquetaId = e.EtiquetaId,
                    Nombre = e.Nombre,
                    Descripcion = e.Descripcion,
                    Color = e.Color,
                    CantidadTareas = e.Tareas.Count
                })
                .ToListAsync(cancellationToken);
        }

        // Tablero al que pertenece la etiqueta: el controlador lo usa para evaluar el permiso. null si no existe.
        public async Task<int?> ObtenerTableroIdAsync(int etiquetaId, CancellationToken cancellationToken = default)
        {
            return await _context.Etiquetas
                .AsNoTracking()
                .Where(e => e.EtiquetaId == etiquetaId)
                .Select(e => (int?)e.TableroId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        // Crea una etiqueta en el tablero.
        public async Task<ResultadoOperacion<EtiquetaDto>> CrearAsync(int tableroId, CrearEtiquetaDto dto, CancellationToken cancellationToken = default)
        {
            if (!await _context.Tableros.AnyAsync(t => t.TableroId == tableroId, cancellationToken))
            {
                return ResultadoOperacion<EtiquetaDto>.NoExiste("El tablero no existe.");
            }

            var nombre = dto.Nombre.Trim();

            // Regla de nombre único: no se repite el nombre dentro del tablero.
            if (await _context.Etiquetas.AnyAsync(e => e.TableroId == tableroId && e.Nombre == nombre, cancellationToken))
            {
                return ResultadoOperacion<EtiquetaDto>.Fallo(nameof(dto.Nombre), "Ya existe una etiqueta con ese nombre en el tablero.");
            }

            var etiqueta = new Etiqueta
            {
                TableroId = tableroId,
                Nombre = nombre,
                Descripcion = dto.Descripcion.Trim(),
                Color = dto.Color
            };

            _context.Etiquetas.Add(etiqueta);
            _auditoria.Registrar(tableroId, $"Creó la etiqueta \"{etiqueta.Nombre}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion<EtiquetaDto>.Exitoso(Mapear(etiqueta, 0), "Etiqueta creada correctamente.");
        }

        // Edita nombre, descripción y color.
        public async Task<ResultadoOperacion<EtiquetaDto>> ActualizarAsync(int etiquetaId, ActualizarEtiquetaDto dto, CancellationToken cancellationToken = default)
        {
            var etiqueta = await _context.Etiquetas.FirstOrDefaultAsync(e => e.EtiquetaId == etiquetaId, cancellationToken);

            if (etiqueta is null)
            {
                return ResultadoOperacion<EtiquetaDto>.NoExiste("La etiqueta no existe.");
            }

            var nombre = dto.Nombre.Trim();

            // Regla de nombre único: no se repite el nombre dentro del tablero.
            if (await _context.Etiquetas.AnyAsync(e => e.TableroId == etiqueta.TableroId && e.Nombre == nombre && e.EtiquetaId != etiquetaId, cancellationToken))
            {
                return ResultadoOperacion<EtiquetaDto>.Fallo(nameof(dto.Nombre), "Ya existe una etiqueta con ese nombre en el tablero.");
            }

            etiqueta.Nombre = nombre;
            etiqueta.Descripcion = dto.Descripcion.Trim();
            etiqueta.Color = dto.Color;
            _auditoria.Registrar(etiqueta.TableroId, $"Editó la etiqueta \"{etiqueta.Nombre}\".");
            await _context.SaveChangesAsync(cancellationToken);

            var cantidadTareas = await _context.TareaEtiquetas.CountAsync(te => te.EtiquetaId == etiquetaId, cancellationToken);
            return ResultadoOperacion<EtiquetaDto>.Exitoso(Mapear(etiqueta, cantidadTareas), "Etiqueta actualizada correctamente.");
        }

        // Elimina una etiqueta que no está en uso.
        public async Task<ResultadoOperacion> EliminarAsync(int etiquetaId, CancellationToken cancellationToken = default)
        {
            var etiqueta = await _context.Etiquetas.FirstOrDefaultAsync(e => e.EtiquetaId == etiquetaId, cancellationToken);

            if (etiqueta is null)
            {
                return ResultadoOperacion.NoExiste("La etiqueta no existe.");
            }

            // Regla de etiqueta en uso: no se elimina si está puesta en alguna tarea (habría que quitarla antes).
            if (await _context.TareaEtiquetas.AnyAsync(te => te.EtiquetaId == etiquetaId, cancellationToken))
            {
                return ResultadoOperacion.Fallo("No se puede eliminar una etiqueta que está asignada a tareas.");
            }

            _context.Etiquetas.Remove(etiqueta);
            _auditoria.Registrar(etiqueta.TableroId, $"Eliminó la etiqueta \"{etiqueta.Nombre}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Etiqueta eliminada correctamente.");
        }

        // Pone una etiqueta en una tarea.
        public async Task<ResultadoOperacion> AsignarATareaAsync(int tareaId, int etiquetaId, CancellationToken cancellationToken = default)
        {
            var tableroTareaId = await ObtenerTableroDeTareaAsync(tareaId, cancellationToken);
            if (tableroTareaId is null)
            {
                return ResultadoOperacion.NoExiste("La tarea no existe.");
            }

            var tableroEtiquetaId = await ObtenerTableroIdAsync(etiquetaId, cancellationToken);
            if (tableroEtiquetaId is null)
            {
                return ResultadoOperacion.NoExiste("La etiqueta no existe.");
            }

            // Regla de mismo tablero: la etiqueta debe ser del tablero de la tarea.
            if (tableroTareaId != tableroEtiquetaId)
            {
                return ResultadoOperacion.Fallo("La etiqueta no pertenece al tablero de la tarea.");
            }

            // Regla de no duplicación: la tarea no puede tener ya esa etiqueta (también lo garantiza un índice único).
            if (await _context.TareaEtiquetas.AnyAsync(te => te.TareaId == tareaId && te.EtiquetaId == etiquetaId, cancellationToken))
            {
                return ResultadoOperacion.Fallo("La tarea ya tiene esa etiqueta.");
            }

            _context.TareaEtiquetas.Add(new TareaEtiqueta { TareaId = tareaId, EtiquetaId = etiquetaId, FechaAsignacion = DateTime.UtcNow });
            var nombreEtiqueta = await _context.Etiquetas.Where(e => e.EtiquetaId == etiquetaId).Select(e => e.Nombre).FirstAsync(cancellationToken);
            var tituloTarea = await _context.Tareas.Where(t => t.TareaId == tareaId).Select(t => t.Titulo).FirstAsync(cancellationToken);
            _auditoria.Registrar(tableroTareaId.Value, $"Agregó la etiqueta \"{nombreEtiqueta}\" a la tarea \"{tituloTarea}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Etiqueta asignada correctamente.");
        }

        // Quita una etiqueta de una tarea.
        public async Task<ResultadoOperacion> QuitarDeTareaAsync(int tareaId, int etiquetaId, CancellationToken cancellationToken = default)
        {
            var asignacion = await _context.TareaEtiquetas
                .FirstOrDefaultAsync(te => te.TareaId == tareaId && te.EtiquetaId == etiquetaId, cancellationToken);

            if (asignacion is null)
            {
                return ResultadoOperacion.NoExiste("La tarea no tiene esa etiqueta.");
            }

            _context.TareaEtiquetas.Remove(asignacion);
            var datos = await _context.TareaEtiquetas.Where(te => te.TareaEtiquetaId == asignacion.TareaEtiquetaId).Select(te => new { te.Etiqueta.TableroId, Etiqueta = te.Etiqueta.Nombre, te.Tarea.Titulo }).FirstAsync(cancellationToken);
            _auditoria.Registrar(datos.TableroId, $"Quitó la etiqueta \"{datos.Etiqueta}\" de la tarea \"{datos.Titulo}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Etiqueta quitada correctamente.");
        }

        // Tablero de la tarea (null si no existe), para validar que etiqueta y tarea sean del mismo tablero.
        private async Task<int?> ObtenerTableroDeTareaAsync(int tareaId, CancellationToken cancellationToken)
        {
            return await _context.Tareas
                .AsNoTracking()
                .Where(t => t.TareaId == tareaId)
                .Select(t => (int?)t.ListaTarea.TableroId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        // Entidad → DTO de respuesta.
        private static EtiquetaDto Mapear(Etiqueta etiqueta, int cantidadTareas) => new()
        {
            EtiquetaId = etiqueta.EtiquetaId,
            Nombre = etiqueta.Nombre,
            Descripcion = etiqueta.Descripcion,
            Color = etiqueta.Color,
            CantidadTareas = cantidadTareas
        };
    }
}
