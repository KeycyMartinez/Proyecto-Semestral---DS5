using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Repositories;
using EnviosExpress.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>Inicio y cierre de sesión. Devuelve el token JWT que usan los demás endpoints.</summary>
    [Route("api/auth")]
    public class AuthController : BaseApiController
    {
        private readonly UsuariosRepository usuarios;
        private readonly TokenService tokens;
        private readonly BitacoraRepository bitacora;

        public AuthController(UsuariosRepository usuarios, TokenService tokens, BitacoraRepository bitacora)
        {
            this.usuarios = usuarios;
            this.tokens = tokens;
            this.bitacora = bitacora;
        }

        /// <summary>POST /api/auth/login — valida usuario y contraseña y devuelve el token.</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginRespuestaDto>> Login(LoginDto dto)
        {
            UsuarioDto usuario = await usuarios.ValidarCredencialesAsync(dto.NombreUsuario, dto.Contrasena);

            if (usuario == null)
            {
                // Si el usuario existe, dejamos constancia del intento fallido (sin guardar la contraseña)
                int? idExistente = await usuarios.ObtenerIdPorNombreAsync(dto.NombreUsuario);
                if (idExistente.HasValue)
                {
                    await bitacora.RegistrarAsync(idExistente.Value, "Login fallido", null,
                        $"Contraseña incorrecta o usuario inactivo ({OrigenCliente()})");
                }
                return Unauthorized(new MensajeDto("Usuario o contraseña incorrectos."));
            }

            await bitacora.RegistrarAsync(usuario.IdUsuario, "Login", null, $"Inicio de sesión ({OrigenCliente()})");
            return Ok(tokens.CrearToken(usuario));
        }

        /// <summary>POST /api/auth/logout — registra el cierre de sesión. El cliente borra su token.</summary>
        [HttpPost("logout")]
        [Authorize]
        public async Task<ActionResult> Logout()
        {
            await bitacora.RegistrarAsync(IdUsuarioActual, "Logout", null, $"Cierre de sesión ({OrigenCliente()})");
            return Mensaje("Sesión cerrada.");
        }

        /// <summary>GET /api/auth/yo — datos del usuario dueño del token.</summary>
        [HttpGet("yo")]
        [Authorize]
        public ActionResult Yo()
        {
            return Ok(new
            {
                IdUsuario = IdUsuarioActual,
                NombreUsuario = User.NombreUsuario(),
                NombreCompleto = User.NombreCompleto(),
                Rol = User.Rol()
            });
        }
    }
}
