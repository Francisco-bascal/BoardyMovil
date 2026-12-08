using Boardy.Backend.Data;
using Boardy.Backend.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Catálogo de roles de tablero (solo lectura): la app lo usa para elegir el rol de un miembro.
    /// </summary>
    public class RolMiembroService : IRolMiembroService
    {
        private readonly AppDbContext _context;

        public RolMiembroService(AppDbContext context)
        {
            _context = context;
        }

        // Roles del catálogo con cuántos miembros los tienen.
        public async Task<IReadOnlyList<RolMiembroDto>> ListarAsync(CancellationToken cancellationToken = default)
        {
            return await _context.RolMiembros
                .AsNoTracking()
                .OrderBy(e => e.RolMiembroId)
                .Select(e => new RolMiembroDto
                {
                    RolMiembroId = e.RolMiembroId,
                    Nombre = e.Nombre,
                    Descripcion = e.Descripcion,
                    CantidadMiembros = e.Miembros.Count
                })
                .ToListAsync(cancellationToken);
        }
    }
}
