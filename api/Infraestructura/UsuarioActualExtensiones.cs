using System.Security.Claims;

namespace EnviosExpress.API.Infraestructura
{
    /// <summary>
    /// Lee los datos del usuario que viene dentro del token JWT.
    /// En un controlador: User.IdUsuario(), User.EsAdmin()...
    /// Reemplaza a la clase estática Sesion de Windows Forms, pero del lado del servidor:
    /// el cliente NO puede inventar su rol porque el token está firmado.
    /// </summary>
    public static class UsuarioActualExtensiones
    {
        public static int IdUsuario(this ClaimsPrincipal usuario)
        {
            string valor = usuario.FindFirst("id")?.Value;
            return int.TryParse(valor, out int id) ? id : 0;
        }

        public static string NombreUsuario(this ClaimsPrincipal usuario)
        {
            return usuario.FindFirst("usuario")?.Value ?? "";
        }

        public static string NombreCompleto(this ClaimsPrincipal usuario)
        {
            return usuario.FindFirst("nombre")?.Value ?? "";
        }

        public static string Rol(this ClaimsPrincipal usuario)
        {
            return usuario.FindFirst("rol")?.Value ?? "";
        }

        public static bool EsAdmin(this ClaimsPrincipal usuario)
        {
            return usuario.IsInRole("Admin");
        }
    }
}
