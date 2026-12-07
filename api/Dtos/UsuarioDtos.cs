using System.ComponentModel.DataAnnotations;

namespace EnviosExpress.API.Dtos
{
    /// <summary>Usuario tal como se muestra (nunca incluye la contraseña).</summary>
    public class UsuarioDto
    {
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public string NombreCompleto { get; set; }
        public string Rol { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
    }

    /// <summary>Datos para crear o modificar un usuario.</summary>
    public class UsuarioGuardarDto
    {
        [Required(ErrorMessage = "Escriba el nombre de usuario.")]
        [StringLength(30, ErrorMessage = "El usuario admite máximo 30 caracteres.")]
        [RegularExpression(@"^\S+$", ErrorMessage = "El usuario no puede contener espacios.")]
        public string NombreUsuario { get; set; }

        [Required(ErrorMessage = "Escriba el nombre completo.")]
        [StringLength(80, ErrorMessage = "El nombre admite máximo 80 caracteres.")]
        public string NombreCompleto { get; set; }

        [Required(ErrorMessage = "Seleccione el rol.")]
        [RegularExpression("^(Admin|Operador)$", ErrorMessage = "El rol debe ser Admin u Operador.")]
        public string Rol { get; set; }

        public bool Activo { get; set; } = true;

        /// <summary>
        /// Obligatoria al crear. Al modificar, si viene vacía se conserva la actual.
        /// El mínimo de 6 caracteres se revisa en el controlador (para aceptar "" = no cambiar).
        /// </summary>
        [StringLength(50, ErrorMessage = "La contraseña admite máximo 50 caracteres.")]
        public string Contrasena { get; set; }
    }
}
