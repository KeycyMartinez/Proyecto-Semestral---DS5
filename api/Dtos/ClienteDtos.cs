using System.ComponentModel.DataAnnotations;

namespace EnviosExpress.API.Dtos
{
    // ===================== REMITENTES =====================
    // Los nombres de las propiedades coinciden con las columnas que ya usaba
    // frmClientes (IdRemitente, Cedula, Nombre...) para no tener que cambiar el formulario.

    public class RemitenteDto
    {
        public int IdRemitente { get; set; }
        public string Cedula { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public string Direccion { get; set; }
        public DateTime FechaRegistro { get; set; }
        public bool Activo { get; set; }
    }

    public class RemitenteGuardarDto
    {
        [Required(ErrorMessage = "Escriba la cédula.")]
        [StringLength(20, ErrorMessage = "La cédula admite máximo 20 caracteres.")]
        public string Cedula { get; set; }

        [Required(ErrorMessage = "Escriba el nombre.")]
        [StringLength(50, ErrorMessage = "El nombre admite máximo 50 caracteres.")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "Escriba el apellido.")]
        [StringLength(50, ErrorMessage = "El apellido admite máximo 50 caracteres.")]
        public string Apellido { get; set; }

        [Required(ErrorMessage = "Escriba el teléfono.")]
        [StringLength(15, ErrorMessage = "El teléfono admite máximo 15 caracteres.")]
        [RegularExpression(@"^[0-9+\- ]+$", ErrorMessage = "El teléfono solo admite números, espacios, + y guiones.")]
        public string Telefono { get; set; }

        /// <summary>Opcional. Se valida en el controlador (puede venir vacío).</summary>
        [StringLength(80, ErrorMessage = "El correo admite máximo 80 caracteres.")]
        public string Correo { get; set; }

        [Required(ErrorMessage = "Escriba la dirección.")]
        [StringLength(150, ErrorMessage = "La dirección admite máximo 150 caracteres.")]
        public string Direccion { get; set; }

        public bool Activo { get; set; } = true;
    }

    // ===================== DESTINATARIOS =====================

    public class DestinatarioDto
    {
        public int IdDestinatario { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Telefono { get; set; }
        public int IdZona { get; set; }
        public string Provincia { get; set; }
        public string Zona { get; set; }
        public decimal TarifaBase { get; set; }
        public string DireccionExacta { get; set; }
        public bool Activo { get; set; }
    }

    public class DestinatarioGuardarDto
    {
        [Required(ErrorMessage = "Escriba el nombre.")]
        [StringLength(50, ErrorMessage = "El nombre admite máximo 50 caracteres.")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "Escriba el apellido.")]
        [StringLength(50, ErrorMessage = "El apellido admite máximo 50 caracteres.")]
        public string Apellido { get; set; }

        [Required(ErrorMessage = "Escriba el teléfono.")]
        [StringLength(15, ErrorMessage = "El teléfono admite máximo 15 caracteres.")]
        [RegularExpression(@"^[0-9+\- ]+$", ErrorMessage = "El teléfono solo admite números, espacios, + y guiones.")]
        public string Telefono { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione la zona del destinatario.")]
        public int IdZona { get; set; }

        [Required(ErrorMessage = "Escriba la dirección exacta.")]
        [StringLength(200, ErrorMessage = "La dirección admite máximo 200 caracteres.")]
        public string DireccionExacta { get; set; }

        public bool Activo { get; set; } = true;
    }
}
