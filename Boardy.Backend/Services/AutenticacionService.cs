using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Boardy.Backend.Comun;
using Boardy.Backend.DTOs;
using Boardy.Backend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Registro e inicio de sesión de la app móvil: valida credenciales con Identity y emite un JWT.
    ///
    /// Reglas que aplica:
    ///   - Mismo mensaje de error para correo inexistente y contraseña incorrecta (no revela qué cuentas existen).
    ///   - Bloqueo por intentos: 5 contraseñas incorrectas seguidas bloquean la cuenta 5 minutos.
    ///   - Una cuenta desactivada no puede iniciar sesión.
    ///   - El token lleva el Id, correo, nombre, roles globales y el sello de seguridad del usuario.
    /// </summary>
    public class AutenticacionService : IAutenticacionService
    {
        private const string MensajeCredencialesInvalidas = "El correo o la contraseña son incorrectos.";

        private readonly UserManager<Usuario> _userManager;
        private readonly SignInManager<Usuario> _signInManager;
        private readonly IUsuarioService _usuarioService;
        private readonly OpcionesJwt _opcionesJwt;

        public AutenticacionService(
            UserManager<Usuario> userManager,
            SignInManager<Usuario> signInManager,
            IUsuarioService usuarioService,
            IOptions<OpcionesJwt> opcionesJwt)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _usuarioService = usuarioService;
            _opcionesJwt = opcionesJwt.Value;
        }

        // Crea la cuenta (con las validaciones de UsuarioService) y devuelve la sesión iniciada.
        public async Task<ResultadoOperacion<SesionDto>> RegistrarAsync(RegistrarUsuarioDto dto)
        {
            var creado = await _usuarioService.CrearAsync(dto);
            if (!creado.Exito)
            {
                return ResultadoOperacion<SesionDto>.Fallo(creado.Mensaje!);
            }

            var usuario = await _userManager.FindByIdAsync(creado.Datos!.UsuarioId);
            return ResultadoOperacion<SesionDto>.Exitoso(await CrearSesionAsync(usuario!));
        }

        // Verifica correo y contraseña y devuelve la sesión (JWT + perfil).
        public async Task<ResultadoOperacion<SesionDto>> IniciarSesionAsync(IniciarSesionDto dto)
        {
            var usuario = await _userManager.FindByEmailAsync(dto.Email.Trim());

            // Mismo mensaje para correo inexistente y contraseña incorrecta: no revela qué cuentas existen.
            if (usuario is null)
            {
                return ResultadoOperacion<SesionDto>.Fallo(MensajeCredencialesInvalidas);
            }

            // lockoutOnFailure: cada contraseña incorrecta suma un intento fallido; al 5.º la cuenta se bloquea.
            var resultado = await _signInManager.CheckPasswordSignInAsync(usuario, dto.Contrasena, lockoutOnFailure: true);

            if (resultado.IsLockedOut)
            {
                return ResultadoOperacion<SesionDto>.Fallo("La cuenta está bloqueada temporalmente por intentos fallidos. Probá más tarde.");
            }

            if (!resultado.Succeeded)
            {
                return ResultadoOperacion<SesionDto>.Fallo(MensajeCredencialesInvalidas);
            }

            // Regla de usuario activo: se chequea después de la contraseña para no revelar el estado a terceros.
            if (!usuario.Estado)
            {
                return ResultadoOperacion<SesionDto>.Fallo("La cuenta está desactivada.");
            }

            return ResultadoOperacion<SesionDto>.Exitoso(await CrearSesionAsync(usuario));
        }

        // Arma y firma el JWT con los datos del usuario. Vence a las DuracionHoras (8 h por defecto).
        private async Task<SesionDto> CrearSesionAsync(Usuario usuario)
        {
            var roles = await _userManager.GetRolesAsync(usuario);
            var expiracion = DateTime.UtcNow.AddHours(_opcionesJwt.DuracionHoras);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuario.Id),
                new(ClaimTypes.Email, usuario.Email!),
                new(ClaimTypes.Name, usuario.Nombre + " " + usuario.Apellido),
                // El sello permite invalidar el token al desactivar al usuario o cambiar su rol.
                new(OpcionesJwt.ClaimSelloSeguridad, await _userManager.GetSecurityStampAsync(usuario))
            };
            claims.AddRange(roles.Select(rol => new Claim(ClaimTypes.Role, rol)));

            var credenciales = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opcionesJwt.Clave)),
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _opcionesJwt.Emisor,
                audience: _opcionesJwt.Audiencia,
                claims: claims,
                expires: expiracion,
                signingCredentials: credenciales);

            return new SesionDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                Expiracion = expiracion,
                Usuario = (await _usuarioService.ObtenerPerfilAsync(usuario.Id)).Datos!
            };
        }
    }
}
