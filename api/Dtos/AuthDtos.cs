using System.ComponentModel.DataAnnotations;

namespace EnviosExpress.API.Dtos
{
    public class LoginDto
    {
        [Required(ErrorMessage = "Escriba el usuario.")]
        public string NombreUsuario { get; set; }

        [Required(ErrorMessage = "Escriba la contraseña.")]
        public string Contrasena { get; set; }
    }

    public class LoginRespuestaDto
    {
        public string Token { get; set; }
        public DateTime Expira { get; set; }
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public string NombreCompleto { get; set; }
        public string Rol { get; set; }
    }
}
