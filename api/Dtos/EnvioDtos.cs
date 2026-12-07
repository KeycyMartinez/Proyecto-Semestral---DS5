using System.ComponentModel.DataAnnotations;

namespace EnviosExpress.API.Dtos
{
    /// <summary>Fila del listado de envíos (sale de la vista vw_PanelEnvios).</summary>
    public class EnvioResumenDto
    {
        public int IdEnvio { get; set; }
        public string Guia { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string Remitente { get; set; }
        public string Destinatario { get; set; }
        public string Provincia { get; set; }
        public string ZonaDestino { get; set; }
        public string SucursalOrigen { get; set; }
        public string SucursalDestino { get; set; }
        public string Servicio { get; set; }
        public string Repartidor { get; set; }
        public int NumPaquetes { get; set; }
        public decimal PesoTotalKg { get; set; }
        public decimal CostoEnvio { get; set; }
        public decimal MontoContraEntrega { get; set; }
        public string EstadoActual { get; set; }
    }

    /// <summary>Toda la información de un envío, con sus paquetes.</summary>
    public class EnvioDetalleDto
    {
        public int IdEnvio { get; set; }
        public string Guia { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public DateTime FechaEstimada { get; set; }
        public string EstadoActual { get; set; }
        public decimal CostoEnvio { get; set; }
        public decimal MontoContraEntrega { get; set; }
        public bool EfectivoLiquidado { get; set; }
        public string Observaciones { get; set; }

        public int IdRemitente { get; set; }
        public string Remitente { get; set; }
        public string CedulaRemitente { get; set; }
        public string TelefonoRemitente { get; set; }

        public int IdDestinatario { get; set; }
        public string Destinatario { get; set; }
        public string TelefonoDestinatario { get; set; }
        public string DireccionExacta { get; set; }
        public int IdZonaDestino { get; set; }
        public string ZonaDestino { get; set; }
        public string Provincia { get; set; }

        public int IdSucursalOrigen { get; set; }
        public string SucursalOrigen { get; set; }
        public int IdSucursalDestino { get; set; }
        public string SucursalDestino { get; set; }

        public int IdServicio { get; set; }
        public string Servicio { get; set; }
        public int DiasEstimados { get; set; }

        public int? IdRepartidor { get; set; }
        public string Repartidor { get; set; }

        public List<PaqueteDto> Paquetes { get; set; } = new List<PaqueteDto>();

        /// <summary>Estados a los que puede pasar ahora (regla de transiciones).</summary>
        public List<string> EstadosSiguientes { get; set; } = new List<string>();
    }

    public class PaqueteDto
    {
        public int IdPaquete { get; set; }
        public string Descripcion { get; set; }
        public decimal PesoKg { get; set; }
        public decimal ValorDeclarado { get; set; }
        public bool Fragil { get; set; }
    }

    public class PaqueteNuevoDto
    {
        [Required(ErrorMessage = "Escriba la descripción del paquete.")]
        [StringLength(100, ErrorMessage = "La descripción admite máximo 100 caracteres.")]
        public string Descripcion { get; set; }

        [Range(0.01, 9999.99, ErrorMessage = "El peso de cada paquete debe estar entre 0.01 y 9999.99 kg.")]
        public decimal PesoKg { get; set; }

        [Range(0, 99999999.99, ErrorMessage = "El valor declarado no puede ser negativo.")]
        public decimal ValorDeclarado { get; set; }

        public bool Fragil { get; set; }
    }

    /// <summary>Datos para registrar un envío. El COSTO NO se recibe: lo calcula la API.</summary>
    public class EnvioCrearDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Seleccione el remitente.")]
        public int IdRemitente { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione el destinatario.")]
        public int IdDestinatario { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione la sucursal de origen.")]
        public int IdSucursalOrigen { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione la sucursal de destino.")]
        public int IdSucursalDestino { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione el tipo de servicio.")]
        public int IdServicio { get; set; }

        [Range(0, 99999999.99, ErrorMessage = "El monto contra entrega no puede ser negativo.")]
        public decimal MontoContraEntrega { get; set; }

        [StringLength(200, ErrorMessage = "Las observaciones admiten máximo 200 caracteres.")]
        public string Observaciones { get; set; }

        [MinLength(1, ErrorMessage = "Agregue al menos un paquete al envío.")]
        public List<PaqueteNuevoDto> Paquetes { get; set; } = new List<PaqueteNuevoDto>();
    }

    /// <summary>Solo se puede editar mientras el envío está "Registrado".</summary>
    public class EnvioEditarDto
    {
        [Range(0, 99999999.99, ErrorMessage = "El monto contra entrega no puede ser negativo.")]
        public decimal MontoContraEntrega { get; set; }

        [StringLength(200, ErrorMessage = "Las observaciones admiten máximo 200 caracteres.")]
        public string Observaciones { get; set; }
    }

    public class EnvioCreadoDto
    {
        public int IdEnvio { get; set; }
        public string Guia { get; set; }
        public decimal CostoEnvio { get; set; }
        public DateTime FechaEstimada { get; set; }
        public List<string> Explicacion { get; set; } = new List<string>();
    }

    // ===================== SEGUIMIENTO =====================

    public class MovimientoDto
    {
        public int IdSeguimiento { get; set; }
        public DateTime FechaHora { get; set; }
        public string Estado { get; set; }
        public string Sucursal { get; set; }
        public string RegistradoPor { get; set; }
        public string Nota { get; set; }
    }

    public class MovimientoNuevoDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Indique el envío.")]
        public int IdEnvio { get; set; }

        /// <summary>Estado que la pantalla mostraba (control de cambios simultáneos).</summary>
        [Required(ErrorMessage = "Indique el estado anterior.")]
        public string EstadoAnterior { get; set; }

        [Required(ErrorMessage = "Seleccione el nuevo estado.")]
        public string EstadoNuevo { get; set; }

        public int? IdRepartidor { get; set; }

        [StringLength(150, ErrorMessage = "La nota admite máximo 150 caracteres.")]
        public string Nota { get; set; }
    }

    public class SeguimientoDto
    {
        public EnvioDetalleDto Envio { get; set; }
        public List<MovimientoDto> Historial { get; set; } = new List<MovimientoDto>();
    }

    // ===================== RASTREO PÚBLICO (sitio web, sin login) =====================
    // No incluye nombres, teléfonos ni direcciones: solo lo necesario para rastrear.

    public class RastreoDto
    {
        public string Guia { get; set; }
        public string EstadoActual { get; set; }
        public string Servicio { get; set; }
        public string SucursalOrigen { get; set; }
        public string Destino { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime FechaEstimada { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public int NumPaquetes { get; set; }
        public List<RastreoMovimientoDto> Historial { get; set; } = new List<RastreoMovimientoDto>();
    }

    public class RastreoMovimientoDto
    {
        public DateTime FechaHora { get; set; }
        public string Estado { get; set; }
        public string Lugar { get; set; }
    }

    /// <summary>Datos mínimos de un envío para calcular alertas.</summary>
    public class EnvioAlertaDto
    {
        public int IdEnvio { get; set; }
        public string Guia { get; set; }
        public string EstadoActual { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public string Servicio { get; set; }
        public int DiasEstimados { get; set; }
        public string Destinatario { get; set; }
    }

    public class EfectivoPendienteDto
    {
        public int IdRepartidor { get; set; }
        public string Repartidor { get; set; }
        public int EntregasPendientes { get; set; }
        public decimal EfectivoPorLiquidar { get; set; }
    }
}
