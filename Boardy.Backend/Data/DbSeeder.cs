using Boardy.Backend.Autorizacion;
using Boardy.Backend.Models;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Data
{
    /// <summary>
    /// Prepara la base al arrancar la API: aplica migraciones y carga los datos mínimos para que el
    /// sistema funcione (rol global Administrador, roles de tablero, un administrador inicial y un
    /// tablero de ejemplo). Cada paso es idempotente: se puede ejecutar en cada arranque sin duplicar nada.
    /// </summary>
    public static class DbSeeder
    {
        // Credenciales del administrador inicial. Solo se usan si la plataforma no tiene ningún administrador;
        // en producción conviene cambiar la contraseña apenas se ingresa.
        private const string EmailAdministrador = "admin@boardy.local";
        private const string PasswordAdministrador = "Admin123$";

        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Crea la base si no existe y aplica las migraciones pendientes (no hace falta correr "dotnet ef database update").
            await context.Database.MigrateAsync();

            await SeedRolesIdentityAsync(scope.ServiceProvider);
            await SeedRolesMiembroAsync(context);
            var (administrador, esPrimerArranque) = await SeedAdministradorAsync(scope.ServiceProvider);

            // El tablero de ejemplo se siembra una sola vez, cuando se crea el administrador inicial:
            // si después se borra, no reaparece ni se tocan los tableros de los usuarios.
            if (esPrimerArranque)
            {
                await SeedTableroDemoAsync(context, administrador!);
            }
        }

        // Rol global de la plataforma (Identity). Solo existe "Administrador": el resto son usuarios comunes.
        private static async Task SeedRolesIdentityAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var nombre in new[] { RolesGlobales.Administrador })
            {
                if (!await roleManager.RoleExistsAsync(nombre))
                {
                    await roleManager.CreateAsync(new IdentityRole(nombre));
                }
            }
        }

        // Catálogo de roles de tablero. Los permisos se resuelven por estos nombres (ver políticas en Program.cs).
        private static async Task SeedRolesMiembroAsync(AppDbContext context)
        {
            var rolesDelSistema = new Dictionary<string, string>
            {
                [RolesTablero.Propietario] = "Dueño del tablero. Administra todo, lo elimina y puede transferir la propiedad.",
                [RolesTablero.Administrador] = "Crea y administra listas, tareas, etiquetas, miembros e invitaciones del tablero.",
                [RolesTablero.Operario] = "Comenta y, en las tareas que tiene asignadas, cambia estado y etiquetas y las mueve.",
                [RolesTablero.Lector] = "Solo consulta el tablero."
            };

            var existentes = await context.RolMiembros.ToListAsync();

            // Se crean los que faltan y se mantienen al día las descripciones de los roles del sistema.
            foreach (var (nombre, descripcion) in rolesDelSistema)
            {
                var rol = existentes.FirstOrDefault(r => r.Nombre == nombre);

                if (rol is null)
                {
                    context.RolMiembros.Add(new RolMiembro { Nombre = nombre, Descripcion = descripcion });
                }
                else
                {
                    rol.Descripcion = descripcion;
                }
            }

            await context.SaveChangesAsync();
        }

        // Solo siembra el administrador inicial si la plataforma no tiene ningún administrador global.
        private static async Task<(Usuario? Administrador, bool EsNuevo)> SeedAdministradorAsync(IServiceProvider services)
        {
            var userManager = services.GetRequiredService<UserManager<Usuario>>();

            // Regla de administrador inicial: si ya hay algún administrador global no se toca nada; así,
            // una vez que existe otro administrador, la cuenta sembrada se puede borrar y no reaparece.
            if ((await userManager.GetUsersInRoleAsync(RolesGlobales.Administrador)).Count > 0)
            {
                return (null, false);
            }

            // Si la cuenta sembrada existe (pero perdió el rol) se le devuelve el rol; si no existe, se crea.
            var administrador = await userManager.FindByEmailAsync(EmailAdministrador);
            var esNuevo = administrador is null;

            if (administrador is null)
            {
                administrador = new Usuario
                {
                    UserName = EmailAdministrador,
                    Email = EmailAdministrador,
                    EmailConfirmed = true,
                    Nombre = "Administrador",
                    Apellido = "Boardy",
                    FechaRegistro = DateTime.UtcNow,
                    Estado = true
                };

                var resultado = await userManager.CreateAsync(administrador, PasswordAdministrador);
                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo crear el usuario administrador: {string.Join(" ", resultado.Errors.Select(e => e.Description))}");
                }
            }

            await userManager.AddToRoleAsync(administrador, RolesGlobales.Administrador);

            return (administrador, esNuevo);
        }

        // Tablero Kanban de ejemplo del administrador inicial: 3 estados base, una lista por estado,
        // algunas tareas y 4 etiquetas. Se arma todo en memoria y se guarda en un único SaveChanges.
        private static async Task SeedTableroDemoAsync(AppDbContext context, Usuario administrador)
        {
            var estados = EstadoTareaService.CrearEstadosBase();
            var rolPropietario = await context.RolMiembros.FirstAsync(r => r.Nombre == RolesTablero.Propietario);

            var tablero = new Tablero
            {
                Nombre = "Tablero de ejemplo",
                Descripcion = "Tablero de demostración con listas y tareas de muestra.",
                PropietarioId = administrador.Id,
                EsKanban = true
            };

            tablero.Miembros.Add(new TableroMiembro
            {
                UsuarioId = administrador.Id,
                FechaAsignacion = DateTime.UtcNow,
                Roles = new List<MiembrosPorRol>
                {
                    new MiembrosPorRol
                    {
                        RolMiembroId = rolPropietario.RolMiembroId,
                        FechaAsignacion = DateTime.UtcNow
                    }
                }
            });

            var listaPendiente = new ListaTarea { Nombre = "Pendiente", Orden = 1, EstadoTarea = estados[0] };
            var listaEnProgreso = new ListaTarea { Nombre = "En progreso", Orden = 2, EstadoTarea = estados[1] };
            var listaFinalizada = new ListaTarea { Nombre = "Finalizada", Orden = 3, EstadoTarea = estados[2] };

            listaPendiente.Tareas.Add(new Tarea
            {
                Titulo = "Definir el alcance del tablero",
                Descripcion = "Acordar con el equipo las columnas y el flujo de trabajo.",
                Prioridad = PrioridadTarea.Alta,
                Orden = 1,
                EstadoTarea = estados[0]
            });

            listaPendiente.Tareas.Add(new Tarea
            {
                Titulo = "Cargar las etiquetas del proyecto",
                Descripcion = "Revisar el catálogo de etiquetas disponibles.",
                Prioridad = PrioridadTarea.Media,
                Orden = 2,
                EstadoTarea = estados[0]
            });

            listaEnProgreso.Tareas.Add(new Tarea
            {
                Titulo = "Implementar el tablero kanban",
                Descripcion = "Mostrar listas y tarjetas con su estado actual.",
                Prioridad = PrioridadTarea.Alta,
                Orden = 1,
                FechaVencimiento = DateTime.UtcNow.AddDays(7),
                EstadoTarea = estados[1]
            });

            listaFinalizada.Tareas.Add(new Tarea
            {
                Titulo = "Configurar Identity",
                Descripcion = "Registro, inicio de sesión y roles de usuario.",
                Prioridad = PrioridadTarea.Alta,
                Orden = 1,
                EstadoTarea = estados[2]
            });

            estados.ForEach(tablero.Estados.Add);
            tablero.Etiquetas.Add(new Etiqueta { Nombre = "Bug", Descripcion = "Error a corregir.", Color = "#DC3545" });
            tablero.Etiquetas.Add(new Etiqueta { Nombre = "Mejora", Descripcion = "Mejora funcional.", Color = "#0D6EFD" });
            tablero.Etiquetas.Add(new Etiqueta { Nombre = "Urgente", Descripcion = "Requiere atención inmediata.", Color = "#FD7E14" });
            tablero.Etiquetas.Add(new Etiqueta { Nombre = "Documentación", Descripcion = "Trabajo de documentación.", Color = "#6C757D" });
            tablero.ListasTarea.Add(listaPendiente);
            tablero.ListasTarea.Add(listaEnProgreso);
            tablero.ListasTarea.Add(listaFinalizada);

            context.Tableros.Add(tablero);
            await context.SaveChangesAsync();
        }
    }
}