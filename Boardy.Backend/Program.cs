// ============================================================================================
// Program.cs — Punto de entrada y configuración de la API de Boardy Móvil.
//
// Qué se configura acá, en orden:
//   1. Controladores y JSON: mensajes de validación en español, enums como texto, null → "".
//   2. Base de datos: EF Core con SQL Server (cadena "DefaultConnection").
//   3. Identity: usuarios, roles globales, reglas de contraseña y bloqueo por intentos fallidos.
//   4. JWT: cómo se valida el token y cuándo deja de servir (usuario desactivado / sello cambiado).
//   5. Políticas de autorización por tablero y por tarea (quién puede hacer qué según su rol).
//   6. Servicios de la aplicación (inyección de dependencias).
//   7. Log de errores en base de datos y manejo global de excepciones.
//   8. Pipeline HTTP: migraciones + datos iniciales, Swagger, archivos estáticos, autenticación.
// ============================================================================================

using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Boardy.Backend.Autorizacion;
using Boardy.Backend.Comun;
using Boardy.Backend.Data;
using Boardy.Backend.Models;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// --- 1. Controladores y JSON ------------------------------------------------------------------
builder.Services.AddControllers(options =>
    {
        // Sin esto, ASP.NET marca como obligatoria toda propiedad string no anulable aunque el DTO
        // no tenga [Required]. Así, lo obligatorio es solo lo que el DTO declara explícitamente.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        // Traduce al español los mensajes de validación por defecto (los que no tienen ErrorMessage propio)
        // y los errores de binding (por ejemplo, mandar texto donde se espera un número).
        options.ModelMetadataDetailsProviders.Add(new MensajesValidacionEsProvider());
        MensajesBindingEs.Aplicar(options.ModelBindingMessageProvider);
    })
    .AddJsonOptions(options =>
    {
        // Los enums viajan como texto ("Alta", "Pendiente") y no como número: el cliente es más legible.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());

        // Un string que llega como null se toma como "": evita NullReferenceException al hacer Trim()
        // en los servicios (por ejemplo, una descripción opcional que el cliente manda en null).
        options.JsonSerializerOptions.Converters.Add(new TextoNuloComoVacioConverter());
    });

// --- 2. Base de datos -------------------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- 3. Identity ------------------------------------------------------------------------------
// AddIdentityCore (y no AddIdentity) porque la API no usa cookies: la sesión es un JWT.
// Reglas de contraseña: las de Identity por defecto → mínimo 6 caracteres, con al menos
// una mayúscula, una minúscula, un número y un símbolo.
builder.Services.AddIdentityCore<Usuario>(options =>
    {
        // Validación: no puede haber dos usuarios con el mismo correo (se compara normalizado,
        // sin importar mayúsculas). Aplica al registro, al alta por admin y a la edición del correo.
        options.User.RequireUniqueEmail = true;

        // Bloqueo por intentos fallidos: tras 5 contraseñas incorrectas seguidas la cuenta queda
        // bloqueada 5 minutos (valores por defecto de Identity). Protege contra fuerza bruta.
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<IdentityRole>()                          // Roles globales (solo "Administrador").
    .AddErrorDescriber<DescriptorErroresIdentity>()    // Mensajes de Identity en español.
    .AddEntityFrameworkStores<AppDbContext>()          // Usuarios y roles se guardan con EF Core.
    .AddSignInManager()                                // Verificación de contraseña con bloqueo.
    .AddDefaultTokenProviders();                       // Token de restablecimiento (admin cambia contraseña).

// --- 4. JWT -----------------------------------------------------------------------------------
// La clave se lee de configuración (en producción, de la variable de entorno Jwt__Clave).
// Si falta o es corta, la API no arranca: es preferible fallar al inicio que firmar tokens inseguros.
var opcionesJwt = builder.Configuration.GetSection(OpcionesJwt.Seccion).Get<OpcionesJwt>();
if (opcionesJwt is null || opcionesJwt.Clave.Length < 32)
{
    throw new InvalidOperationException("Falta configurar Jwt:Clave (al menos 32 caracteres).");
}

builder.Services.Configure<OpcionesJwt>(builder.Configuration.GetSection(OpcionesJwt.Seccion));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Un token es válido solo si: lo emitió esta API (Issuer), es para la app móvil (Audience),
        // la firma coincide con nuestra clave y no está vencido (Lifetime, 8 horas por defecto).
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = opcionesJwt.Emisor,
            ValidateAudience = true,
            ValidAudience = opcionesJwt.Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opcionesJwt.Clave)),
            ValidateLifetime = true
        };

        // Validación extra en cada request: un JWT no se puede "revocar", así que además de la firma
        // se consulta al usuario en la base. El token se rechaza (401) si:
        //   - el usuario ya no existe o fue desactivado por un administrador (Estado = false), o
        //   - su sello de seguridad cambió: pasa al cambiar la contraseña, el rol global o al eliminar
        //     la cuenta. El sello va dentro del token al emitirlo; si no coincide, el token es viejo.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async contexto =>
            {
                var userManager = contexto.HttpContext.RequestServices.GetRequiredService<UserManager<Usuario>>();
                var usuarioId = contexto.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var usuario = usuarioId is null ? null : await userManager.FindByIdAsync(usuarioId);

                if (usuario is null || !usuario.Estado
                    || usuario.SecurityStamp != contexto.Principal!.FindFirstValue(OpcionesJwt.ClaimSelloSeguridad))
                {
                    contexto.Fail("La sesión ya no es válida.");
                }
            }
        };
    });

// --- 5. Políticas de autorización ---------------------------------------------------------------
// Los permisos dentro de un tablero dependen del ROL DEL MIEMBRO en ese tablero (no del rol global).
// Cada política lista qué roles la cumplen; RolTableroHandler hace la consulta a la base.
//
//   Política              | Propietario | Administrador | Operario | Lector | Para qué se usa
//   ----------------------|-------------|---------------|----------|--------|------------------------------------------
//   VerTablero            |     ✔       |      ✔        |    ✔     |   ✔    | Ver tablero, listas, tareas, miembros
//   ColaborarEnTablero    |     ✔       |      ✔        |    ✔     |        | Comentar
//   AdministrarTablero    |     ✔       |      ✔        |          |        | ABM de listas, tareas, etiquetas, estados,
//                         |             |               |          |        | miembros, invitaciones; ver auditoría
//   GestionarTablero      |     ✔       |               |          |        | Eliminar tablero, transferir propiedad
//   TrabajarEnTarea       | Propietario y Administrador siempre; Operario solo en tareas que tiene asignadas
//                         | (cambiar estado, mover, poner/quitar etiquetas). Lo evalúa TrabajoEnTareaHandler.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(PoliticasTablero.VerTablero, politica => politica.AddRequirements(
        new RolTableroRequirement(RolesTablero.Propietario, RolesTablero.Administrador, RolesTablero.Operario, RolesTablero.Lector)));

    options.AddPolicy(PoliticasTablero.ColaborarEnTablero, politica => politica.AddRequirements(
        new RolTableroRequirement(RolesTablero.Propietario, RolesTablero.Administrador, RolesTablero.Operario)));

    options.AddPolicy(PoliticasTablero.AdministrarTablero, politica => politica.AddRequirements(
        new RolTableroRequirement(RolesTablero.Propietario, RolesTablero.Administrador)));

    options.AddPolicy(PoliticasTablero.GestionarTablero, politica => politica.AddRequirements(
        new RolTableroRequirement(RolesTablero.Propietario)));

    options.AddPolicy(PoliticasTarea.TrabajarEnTarea, politica => politica.AddRequirements(
        new TrabajoEnTareaRequirement()));
});

// Scoped porque los handlers consultan la base con el AppDbContext de la request.
builder.Services.AddScoped<IAuthorizationHandler, RolTableroHandler>();
builder.Services.AddScoped<IAuthorizationHandler, TrabajoEnTareaHandler>();

// --- 6. Servicios de la aplicación (cada uno registrado contra su interfaz) ----------------------
builder.Services.AddScoped<IAutenticacionService, AutenticacionService>();
builder.Services.AddScoped<IEstadoTareaService, EstadoTareaService>();
builder.Services.AddScoped<IRolMiembroService, RolMiembroService>();
builder.Services.AddScoped<ITableroService, TableroService>();
builder.Services.AddScoped<IMiembroTableroService, MiembroTableroService>();
builder.Services.AddScoped<IInvitacionService, InvitacionService>();
builder.Services.AddScoped<IListaTareaService, ListaTareaService>();
builder.Services.AddScoped<IEtiquetaService, EtiquetaService>();
builder.Services.AddScoped<ITareaService, TareaService>();
builder.Services.AddScoped<IComentarioService, ComentarioService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<IFotoPerfilService, FotoPerfilService>();
builder.Services.AddScoped<IRegistroErrorService, RegistroErrorService>();

// --- 7. Log de errores y excepciones -------------------------------------------------------------
// Todo lo que se loguea con nivel Error (por ejemplo, una excepción no controlada) pasa por:
// ILogger → BaseDatosLoggerProvider → cola en memoria → GuardadoRegistroErroresService → tabla RegistrosError.
// La cola desacopla: el logger no puede esperar a la base, y el guardado ocurre en segundo plano.
builder.Services.AddSingleton<ColaRegistroErrores>();
builder.Services.AddSingleton<ILoggerProvider, BaseDatosLoggerProvider>();
builder.Services.AddHostedService<GuardadoRegistroErroresService>();

// Respuestas de error con formato estándar ProblemDetails (RFC 9110) en toda la API.
builder.Services.AddProblemDetails();

// Permite leer el usuario de la request fuera de los controladores (auditoría, logger, DbContext).
builder.Services.AddHttpContextAccessor();

// Swagger con botón "Authorize" para probar los endpoints con un JWT.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var esquema = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = JwtBearerDefaults.AuthenticationScheme,
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = JwtBearerDefaults.AuthenticationScheme }
    };

    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, esquema);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [esquema] = Array.Empty<string>() });
});

// --- 8. Pipeline HTTP -----------------------------------------------------------------------------
var app = builder.Build();

// Aplica las migraciones pendientes y siembra los datos iniciales (roles, admin, tablero de ejemplo).
await DbSeeder.SeedAsync(app.Services);

// Manejo global de excepciones: lo inesperado se registra como Error (llega a la tabla de errores)
// y el cliente recibe un 500 genérico, sin detalles internos (ni stack trace ni mensajes de SQL).
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    // Solo fuera de desarrollo: el emulador y el teléfono por USB llaman por HTTP sin certificado.
    app.UseHttpsRedirection();
}

// Sirve wwwroot: ahí están las fotos de perfil subidas (/uploads/...).
app.UseStaticFiles();

// El orden importa: primero se identifica al usuario (JWT) y después se evalúan sus permisos.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
