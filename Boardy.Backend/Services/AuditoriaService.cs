using System.Security.Claims;
using Boardy.Backend.Comun;
using Boardy.Backend.Data;
using Boardy.Backend.DTOs;
using Boardy.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Auditoría de cada tablero: registra quién hizo qué y cuándo, y la consulta paginada.
    /// La usan todos los servicios de tableros; la ven Propietario y Administrador.
    /// </summary>
    public class AuditoriaService : IAuditoriaService
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditoriaService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // Agrega la acción al contexto SIN guardar: se guarda con el SaveChanges de la operación auditada,
        // así la acción y su registro quedan en la misma transacción (o se guardan los dos, o ninguno).
        // Sin usuario autenticado (por ejemplo, el seeder) no se registra nada.
        public void Registrar(int tableroId, string accion)
        {
            var usuarioId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (usuarioId is null)
            {
                return;
            }

            _context.RegistrosAuditoria.Add(new RegistroAuditoria
            {
                TableroId = tableroId,
                UsuarioId = usuarioId,
                Accion = accion,
                Fecha = DateTime.UtcNow
            });
        }

        // Acciones del tablero, de la más reciente a la más vieja, de a 50; opcionalmente de un solo usuario.
        public async Task<Pagina<RegistroAuditoriaDto>> ListarAsync(int tableroId, string? usuarioId, int pagina, CancellationToken cancellationToken = default)
        {
            var numero = Math.Max(1, pagina);
            var registros = _context.RegistrosAuditoria
                .AsNoTracking()
                .Where(r => r.TableroId == tableroId && (string.IsNullOrEmpty(usuarioId) || r.UsuarioId == usuarioId));

            return new Pagina<RegistroAuditoriaDto>
            {
                Numero = numero,
                TotalElementos = await registros.CountAsync(cancellationToken),
                Elementos = await registros
                    .OrderByDescending(r => r.Fecha)
                    .Skip((numero - 1) * Pagina<RegistroAuditoriaDto>.Tamanio)
                    .Take(Pagina<RegistroAuditoriaDto>.Tamanio)
                    .Select(r => new RegistroAuditoriaDto
                    {
                        UsuarioNombre = r.Usuario.Nombre + " " + r.Usuario.Apellido,
                        Accion = r.Accion,
                        Fecha = r.Fecha
                    })
                    .ToListAsync(cancellationToken)
            };
        }
    }
}
