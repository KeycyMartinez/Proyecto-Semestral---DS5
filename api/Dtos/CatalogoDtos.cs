using System.ComponentModel.DataAnnotations;

namespace EnviosExpress.API.Dtos
{
    // ===================== ZONAS =====================

    public class ZonaDto
    {
        public int IdZona { get; set; }
        public string Provincia { get; set; }
        public string Nombre { get; set; }
        public decimal TarifaBase { get; set; }
        public bool Activa { get; set; }
    }

    public class ZonaGuardarDto
    {
        [Required(ErrorMessage = "Escriba la provincia.")]
        [StringLength(40, ErrorMessage = "La provincia admite máximo 40 caracteres.")]
        public string Provincia { get; set; }

        [Required(ErrorMessage = "Escriba el nombre de la zona.")]
        [StringLength(50, ErrorMessage = "El nombre admite máximo 50 caracteres.")]
        public string Nombre { get; set; }

        [Range(0, 999999.99, ErrorMessage = "La tarifa base no puede ser negativa.")]
        public decimal TarifaBase { get; set; }

        public bool Activa { get; set; } = true;
    }

    // ===================== TIPOS DE SERVICIO =====================

    public class ServicioDto
    {
        public int IdServicio { get; set; }
        public string Nombre { get; set; }
        public decimal PrecioPorKg { get; set; }
        public int DiasEstimados { get; set; }
        public bool Activo { get; set; }
    }

    public class ServicioGuardarDto
    {
        [Required(ErrorMessage = "Escriba el nombre del servicio.")]
        [StringLength(30, ErrorMessage = "El nombre admite máximo 30 caracteres.")]
        public string Nombre { get; set; }

        [Range(0, 9999.99, ErrorMessage = "El precio por kg debe estar entre 0 y 9999.99.")]
        public decimal PrecioPorKg { get; set; }

        [Range(0, 60, ErrorMessage = "Los días estimados deben estar entre 0 y 60 (0 = mismo día).")]
        public int DiasEstimados { get; set; }

        public bool Activo { get; set; } = true;
    }

    // ===================== SUCURSALES =====================

    public class SucursalDto
    {
        public int IdSucursal { get; set; }
        public string Nombre { get; set; }
        public int IdZona { get; set; }
        public string Zona { get; set; }
        public string Provincia { get; set; }
        public string Direccion { get; set; }
        public string Telefono { get; set; }
        public string Encargado { get; set; }
        public bool Activa { get; set; }
    }

    public class SucursalPublicaDto
    {
        public string Nombre { get; set; }
        public string Provincia { get; set; }
        public string Direccion { get; set; }
        public string Telefono { get; set; }
    }

    public class SucursalGuardarDto
    {
        [Required(ErrorMessage = "Escriba el nombre de la sucursal.")]
        [StringLength(60, ErrorMessage = "El nombre admite máximo 60 caracteres.")]
        public string Nombre { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione la zona de la sucursal.")]
        public int IdZona { get; set; }

        [Required(ErrorMessage = "Escriba la dirección.")]
        [StringLength(150, ErrorMessage = "La dirección admite máximo 150 caracteres.")]
        public string Direccion { get; set; }

        [Required(ErrorMessage = "Escriba el teléfono.")]
        [StringLength(15, ErrorMessage = "El teléfono admite máximo 15 caracteres.")]
        [RegularExpression(@"^[0-9+\- ]+$", ErrorMessage = "El teléfono solo admite números, espacios, + y guiones.")]
        public string Telefono { get; set; }

        [Required(ErrorMessage = "Escriba el nombre del encargado.")]
        [StringLength(80, ErrorMessage = "El encargado admite máximo 80 caracteres.")]
        public string Encargado { get; set; }

        public bool Activa { get; set; } = true;
    }

    // ===================== REPARTIDORES =====================

    public class RepartidorDto
    {
        public int IdRepartidor { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Cedula { get; set; }
        public string Telefono { get; set; }
        public string Vehiculo { get; set; }
        public int IdSucursal { get; set; }
        public string Sucursal { get; set; }
        public bool Activo { get; set; }
    }

    public class RepartidorGuardarDto
    {
        [Required(ErrorMessage = "Escriba el nombre.")]
        [StringLength(50, ErrorMessage = "El nombre admite máximo 50 caracteres.")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "Escriba el apellido.")]
        [StringLength(50, ErrorMessage = "El apellido admite máximo 50 caracteres.")]
        public string Apellido { get; set; }

        [Required(ErrorMessage = "Escriba la cédula.")]
        [StringLength(20, ErrorMessage = "La cédula admite máximo 20 caracteres.")]
        public string Cedula { get; set; }

        [Required(ErrorMessage = "Escriba el teléfono.")]
        [StringLength(15, ErrorMessage = "El teléfono admite máximo 15 caracteres.")]
        [RegularExpression(@"^[0-9+\- ]+$", ErrorMessage = "El teléfono solo admite números, espacios, + y guiones.")]
        public string Telefono { get; set; }

        [Required(ErrorMessage = "Escriba el vehículo (Moto, Auto, Bicicleta...).")]
        [StringLength(30, ErrorMessage = "El vehículo admite máximo 30 caracteres.")]
        public string Vehiculo { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione la sucursal base.")]
        public int IdSucursal { get; set; }

        public bool Activo { get; set; } = true;
    }
}
