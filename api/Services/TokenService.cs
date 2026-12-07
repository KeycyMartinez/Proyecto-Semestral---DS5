using System.Security.Claims;
using System.Text;
using EnviosExpress.API.Dtos;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EnviosExpress.API.Services
{
    /// <summary>
    /// Crea el token JWT que recibe el cliente al iniciar sesión.
    /// El token lleva el id, usuario, nombre y rol, y va FIRMADO con la clave del servidor:
    /// si alguien lo modifica (por ejemplo, para cambiarse el rol), la firma deja de ser válida.
    /// </summary>
    public class TokenService
    {
        private readonly IConfiguration configuracion;

        public TokenService(IConfiguration configuracion)
        {
            this.configuracion = configuracion;
        }

        public LoginRespuestaDto CrearToken(UsuarioDto usuario)
        {
            int horas = configuracion.GetValue("Jwt:HorasExpiracion", 8);
            DateTime expira = DateTime.UtcNow.AddHours(horas);

            List<Claim> claims = new List<Claim>
            {
                new Claim("id", usuario.IdUsuario.ToString()),
                new Claim("usuario", usuario.NombreUsuario),
                new Claim("nombre", usuario.NombreCompleto),
                new Claim("rol", usuario.Rol)
            };

            SymmetricSecurityKey clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuracion["Jwt:Clave"]));

            SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = expira,
                Issuer = configuracion["Jwt:Emisor"],
                Audience = configuracion["Jwt:Audiencia"],
                SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256)
            };

            string token = new JsonWebTokenHandler().CreateToken(descriptor);

            return new LoginRespuestaDto
            {
                Token = token,
                Expira = expira.ToLocalTime(),
                IdUsuario = usuario.IdUsuario,
                NombreUsuario = usuario.NombreUsuario,
                NombreCompleto = usuario.NombreCompleto,
                Rol = usuario.Rol
            };
        }
    }
}
