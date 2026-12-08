using Boardy.Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using System.Security.Claims;

namespace Boardy.Backend.Data
{
    /// <summary>
    /// Contexto de EF Core: define las tablas (DbSet) y su configuración con Fluent API.
    /// Hereda de IdentityDbContext, que agrega las tablas de usuarios y roles de ASP.NET Core Identity.
    ///
    /// Resumen de lo que se configura en OnModelCreating:
    ///   - Claves primarias: siempre &lt;Entidad&gt;Id.
    ///   - Índices únicos (la base garantiza la regla aunque lleguen dos pedidos a la vez):
    ///       * Un usuario es miembro de un tablero una sola vez        (TableroMiembros: TableroId + UsuarioId)
    ///       * Un miembro tiene un único rol en el tablero              (MiembrosPorRol: TableroMiembroId)
    ///       * Nombre de rol de tablero único                           (RolMiembros: Nombre)
    ///       * Una sola invitación pendiente por usuario y tablero      (InvitacionTableros, filtrado por Estado)
    ///       * En Kanban, una sola lista por estado                     (ListaTareas, filtrado por EstadoTareaId)
    ///       * Nombre de estado único dentro del tablero                (EstadoTareas: TableroId + Nombre)
    ///       * Nombre de etiqueta único dentro del tablero              (Etiquetas: TableroId + Nombre)
    ///       * Un miembro asignado una sola vez a la misma tarea        (TareaMiembros: TareaId + TableroMiembroId)
    ///       * Una etiqueta puesta una sola vez en la misma tarea       (TareaEtiquetas: TareaId + EtiquetaId)
    ///   - Borrado:
    ///       * Cascade: lo que "pertenece" al padre se borra con él (ej. las tareas de una lista).
    ///       * Restrict / NoAction: no se puede borrar algo que otro registro usa (ej. un estado usado
    ///         por una tarea). Los servicios validan esto antes y devuelven un mensaje claro.
    ///   - Enums guardados como texto (Prioridad, Estado de invitación): la base es legible.
    ///   - Auditoría automática de creación/modificación en SaveChanges.
    /// </summary>
    public class AppDbContext : IdentityDbContext<Usuario>
    {
        // Para saber qué usuario hace la request y completar UsuarioCreacionId / UsuarioModificacionId.
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor httpContextAccessor) : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        // Una propiedad por tabla. Los usuarios y roles globales vienen de IdentityDbContext (Users, Roles, UserRoles).
        public DbSet<Comentario> Comentarios { get; set; } = null!;
        public DbSet<Tablero> Tableros { get; set; } = null!;
        public DbSet<TableroMiembro> TableroMiembros { get; set; } = null!;
        public DbSet<RolMiembro> RolMiembros { get; set; } = null!;
        public DbSet<MiembrosPorRol> MiembrosPorRol { get; set; } = null!;
        public DbSet<InvitacionTablero> InvitacionTableros { get; set; } = null!;
        public DbSet<ListaTarea> ListaTareas { get; set; } = null!;
        public DbSet<Tarea> Tareas { get; set; } = null!;
        public DbSet<EstadoTarea> EstadoTareas { get; set; } = null!;
        public DbSet<TareaMiembro> TareaMiembros { get; set; } = null!;
        public DbSet<Etiqueta> Etiquetas { get; set; } = null!;
        public DbSet<TareaEtiqueta> TareaEtiquetas { get; set; } = null!;
        public DbSet<RegistroAuditoria> RegistrosAuditoria { get; set; } = null!;
        public DbSet<RegistroError> RegistrosError { get; set; } = null!;

        // Se sobrescriben los dos SaveChanges para que la auditoría se complete siempre, sin que
        // cada servicio tenga que acordarse de hacerlo.
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyAuditInformation();
            return await base.SaveChangesAsync(cancellationToken);
        }

        public override int SaveChanges()
        {
            ApplyAuditInformation();
            return base.SaveChanges();
        }

        // Completa los campos de AuditableEntity (Tablero, ListaTarea, Tarea, Comentario) antes de guardar:
        //   - Al crear: fecha de creación (UTC) y quién lo creó.
        //   - Al modificar: fecha de modificación y quién lo modificó; además se bloquea que se pisen
        //     los datos de creación, por si una entidad llega con esos campos vacíos o alterados.
        private void ApplyAuditInformation()
        {
            var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

            foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.FechaCreacion = DateTime.UtcNow;
                    entry.Entity.UsuarioCreacionId = userId;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.FechaModificacion = DateTime.UtcNow;
                    entry.Entity.UsuarioModificacionId = userId;

                    entry.Property(nameof(AuditableEntity.FechaCreacion)).IsModified = false;
                    entry.Property(nameof(AuditableEntity.UsuarioCreacionId)).IsModified = false;
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // IdentityDbContext crea sus tablas estándar. El sistema usa AspNetUsers, AspNetRoles y AspNetUserRoles.
            // AspNetUserClaims, AspNetUserLogins, AspNetUserTokens y AspNetRoleClaims quedan vacías: son boilerplate
            // de Identity (claims, login externo, tokens persistidos) y no conviene eliminarlas porque su
            // UserStore/RoleStore espera que existan; quitarlas obligaría a reescribir esos almacenes.
            base.OnModelCreating(modelBuilder);

            // Comentario: pertenece a una tarea y tiene un autor.
            modelBuilder.Entity<Comentario>(entity =>
            {
                entity.HasKey(c => c.ComentarioId);
                // Restrict: no se borra un usuario que tiene comentarios. Por eso al eliminar una cuenta
                // el usuario se anonimiza ("Usuario eliminado") en vez de borrarse: sus comentarios quedan.
                entity.HasOne(c => c.Usuario).WithMany(u => u.Comentarios).HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Restrict);
                // Cascade: al borrar la tarea se borran sus comentarios.
                entity.HasOne(c => c.Tarea).WithMany(t => t.Comentarios).HasForeignKey(c => c.TareaId).OnDelete(DeleteBehavior.Cascade);
            });

            // Tablero: tiene un usuario propietario.
            modelBuilder.Entity<Tablero>(entity =>
            {
                entity.HasKey(t => t.TableroId);
                // Restrict: no se puede borrar un usuario que es propietario de un tablero
                // (antes tiene que transferir la propiedad o eliminar el tablero).
                entity.HasOne(t => t.Propietario).WithMany(u => u.TablerosPropios).HasForeignKey(t => t.PropietarioId).OnDelete(DeleteBehavior.Restrict);
            });

            // TableroMiembro: tabla intermedia Usuario ↔ Tablero (quién pertenece a qué tablero).
            modelBuilder.Entity<TableroMiembro>(entity =>
            {
                entity.HasKey(tm => tm.TableroMiembroId);
                // Índice único: un usuario no puede figurar dos veces como miembro del mismo tablero.
                entity.HasIndex(tm => new { tm.TableroId, tm.UsuarioId }).IsUnique();
                // Cascade: al borrar el tablero se borran sus membresías.
                entity.HasOne(tm => tm.Tablero).WithMany(t => t.Miembros).HasForeignKey(tm => tm.TableroId).OnDelete(DeleteBehavior.Cascade);
                // Restrict: un usuario con membresías no se borra (se anonimiza al eliminar la cuenta).
                entity.HasOne(tm => tm.Usuario).WithMany(u => u.TablerosMiembro).HasForeignKey(tm => tm.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            });

            // RolMiembro: catálogo fijo de roles de tablero (Propietario, Administrador, Operario, Lector).
            modelBuilder.Entity<RolMiembro>(entity =>
            {
                entity.HasKey(r => r.RolMiembroId);
                // Índice único: los permisos se resuelven por nombre de rol, no puede haber dos iguales.
                entity.HasIndex(r => r.Nombre).IsUnique();
            });

            // MiembrosPorRol: qué rol tiene cada miembro en su tablero.
            modelBuilder.Entity<MiembrosPorRol>(entity =>
            {
                entity.HasKey(m => m.MiembroPorRolId);
                // Índice único: un miembro tiene un único rol en el tablero. Cambiar de rol reemplaza la fila.
                entity.HasIndex(m => m.TableroMiembroId).IsUnique();
                // Cascade: al quitar al miembro se borra su rol.
                entity.HasOne(m => m.TableroMiembro).WithMany(tm => tm.Roles).HasForeignKey(m => m.TableroMiembroId).OnDelete(DeleteBehavior.Cascade);
                // Restrict: no se puede borrar un rol del catálogo mientras algún miembro lo tenga.
                entity.HasOne(m => m.RolMiembro).WithMany(r => r.Miembros).HasForeignKey(m => m.RolMiembroId).OnDelete(DeleteBehavior.Restrict);
            });

            // InvitacionTablero: invitación de un usuario (invitador) a otro (invitado) para unirse a un tablero.
            modelBuilder.Entity<InvitacionTablero>(entity =>
            {
                entity.HasKey(i => i.InvitacionTableroId);
                // El estado (Pendiente, Aceptada, Rechazada, Cancelada) se guarda como texto.
                entity.Property(i => i.Estado).HasConversion<string>().HasMaxLength(50);
                // Índice único FILTRADO: un usuario puede tener solo una invitación PENDIENTE por tablero.
                // Las ya respondidas o canceladas no cuentan, así que se lo puede volver a invitar después.
                entity.HasIndex(i => new { i.TableroId, i.UsuarioInvitadoId }).IsUnique().HasFilter("[Estado] = 'Pendiente'");
                // Dos relaciones con Usuario (invitado e invitador), ambas Restrict: un usuario con
                // invitaciones no se borra; al eliminar la cuenta, sus invitaciones se borran a mano.
                entity.HasOne(i => i.UsuarioInvitado).WithMany(u => u.InvitacionesRecibidas).HasForeignKey(i => i.UsuarioInvitadoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(i => i.UsuarioInvitador).WithMany(u => u.InvitacionesEnviadas).HasForeignKey(i => i.UsuarioInvitadorId).OnDelete(DeleteBehavior.Restrict);
                // Cascade: al borrar el tablero se borran sus invitaciones.
                entity.HasOne(i => i.Tablero).WithMany(t => t.Invitaciones).HasForeignKey(i => i.TableroId).OnDelete(DeleteBehavior.Cascade);
            });

            // ListaTarea: columna del tablero. En Kanban tiene un estado; en esquema libre, no.
            modelBuilder.Entity<ListaTarea>(entity =>
            {
                entity.HasKey(l => l.ListaTareaId);
                // Cascade: al borrar el tablero se borran sus listas (y por cascada, sus tareas).
                entity.HasOne(l => l.Tablero).WithMany(t => t.ListasTarea).HasForeignKey(l => l.TableroId).OnDelete(DeleteBehavior.Cascade);
                // Restrict: no se puede borrar un estado que alguna lista usa.
                entity.HasOne(l => l.EstadoTarea).WithMany(e => e.Listas).HasForeignKey(l => l.EstadoTareaId).OnDelete(DeleteBehavior.Restrict);
                // Índice único FILTRADO: en Kanban, una sola lista por estado dentro del tablero (mover una
                // tarea a una lista define su estado, así que dos listas con el mismo estado serían ambiguas).
                // Las listas sin estado (esquema libre) no cuentan.
                entity.HasIndex(l => new { l.TableroId, l.EstadoTareaId }).IsUnique().HasFilter("[EstadoTareaId] IS NOT NULL");
            });

            // Tarea: tarjeta dentro de una lista.
            modelBuilder.Entity<Tarea>(entity =>
            {
                entity.HasKey(t => t.TareaId);
                // La prioridad (Baja, Media, Alta) se guarda como texto.
                entity.Property(t => t.Prioridad).HasConversion<string>().HasMaxLength(50);
                // Cascade: al borrar la lista se borran sus tareas.
                entity.HasOne(t => t.ListaTarea).WithMany(l => l.Tareas).HasForeignKey(t => t.ListaTareaId).OnDelete(DeleteBehavior.Cascade);
                // Restrict: no se puede borrar un estado que alguna tarea usa.
                entity.HasOne(t => t.EstadoTarea).WithMany(e => e.Tareas).HasForeignKey(t => t.EstadoTareaId).OnDelete(DeleteBehavior.Restrict);
            });

            // EstadoTarea: estados propios de cada tablero (3 base fijos + los que agregue el tablero).
            modelBuilder.Entity<EstadoTarea>(entity =>
            {
                entity.HasKey(e => e.EstadoTareaId);
                // Índice único: no se repite el nombre de un estado dentro del mismo tablero.
                entity.HasIndex(e => new { e.TableroId, e.Nombre }).IsUnique();
                // NoAction: SQL Server no admite dos caminos de cascada hacia la misma tabla
                // (Tablero → Estado → Tarea y Tablero → Lista → Tarea). Por eso, al eliminar un tablero,
                // TableroService borra primero las listas (y sus tareas) y después los estados, a mano.
                entity.HasOne(e => e.Tablero).WithMany(t => t.Estados).HasForeignKey(e => e.TableroId).OnDelete(DeleteBehavior.NoAction);
            });

            // TareaMiembro: tabla intermedia Tarea ↔ miembro del tablero (responsables asignados).
            modelBuilder.Entity<TareaMiembro>(entity =>
            {
                entity.HasKey(tm => tm.TareaMiembroId);
                // Índice único: un miembro no se asigna dos veces a la misma tarea.
                entity.HasIndex(tm => new { tm.TareaId, tm.TableroMiembroId }).IsUnique();
                // Cascade: al borrar la tarea se borran sus asignaciones.
                entity.HasOne(tm => tm.Tarea).WithMany(t => t.MiembrosAsignados).HasForeignKey(tm => tm.TareaId).OnDelete(DeleteBehavior.Cascade);
                // Restrict: al quitar un miembro del tablero, el servicio borra antes sus asignaciones.
                entity.HasOne(tm => tm.TableroMiembro).WithMany(tm => tm.TareasAsignadas).HasForeignKey(tm => tm.TableroMiembroId).OnDelete(DeleteBehavior.Restrict);
            });

            // Etiqueta: etiquetas propias de cada tablero.
            modelBuilder.Entity<Etiqueta>(entity =>
            {
                entity.HasKey(e => e.EtiquetaId);
                // Índice único: no se repite el nombre de una etiqueta dentro del mismo tablero.
                entity.HasIndex(e => new { e.TableroId, e.Nombre }).IsUnique();
                // Cascade: al borrar el tablero se borran sus etiquetas.
                entity.HasOne(e => e.Tablero).WithMany(t => t.Etiquetas).HasForeignKey(e => e.TableroId).OnDelete(DeleteBehavior.Cascade);
            });

            // RegistroAuditoria: historial de acciones de cada tablero.
            modelBuilder.Entity<RegistroAuditoria>(entity =>
            {
                entity.HasKey(r => r.RegistroAuditoriaId);
                // Índice para la consulta más común: registros de un tablero ordenados por fecha.
                entity.HasIndex(r => new { r.TableroId, r.Fecha });
                // Cascade: la auditoría pertenece al tablero; si se elimina el tablero, se elimina su historial.
                entity.HasOne(r => r.Tablero).WithMany().HasForeignKey(r => r.TableroId).OnDelete(DeleteBehavior.Cascade);
                // Restrict: el autor de una acción no se borra (se anonimiza), así el historial queda completo.
                entity.HasOne(r => r.Usuario).WithMany().HasForeignKey(r => r.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            });

            // RegistroError: log de errores del sistema. No se relaciona con otras tablas.
            modelBuilder.Entity<RegistroError>(entity =>
            {
                entity.HasKey(r => r.RegistroErrorId);
                // Índice por fecha: el log se lista del más reciente al más viejo.
                entity.HasIndex(r => r.Fecha);
            });

            // TareaEtiqueta: tabla intermedia Tarea ↔ Etiqueta.
            modelBuilder.Entity<TareaEtiqueta>(entity =>
            {
                entity.HasKey(te => te.TareaEtiquetaId);
                // Índice único: una etiqueta se pone una sola vez en la misma tarea.
                entity.HasIndex(te => new { te.TareaId, te.EtiquetaId }).IsUnique();
                // Cascade: al borrar la tarea se quitan sus etiquetas.
                entity.HasOne(te => te.Tarea).WithMany(t => t.Etiquetas).HasForeignKey(te => te.TareaId).OnDelete(DeleteBehavior.Cascade);
                // Restrict: no se borra una etiqueta en uso (el servicio lo avisa antes).
                entity.HasOne(te => te.Etiqueta).WithMany(e => e.Tareas).HasForeignKey(te => te.EtiquetaId).OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
