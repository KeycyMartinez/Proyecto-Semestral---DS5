using System.ComponentModel.DataAnnotations;

namespace EnviosExpress.API.Dtos
{
    // ===================== COTIZACIÓN INTELIGENTE =====================

    public class CotizacionSolicitudDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Seleccione la sucursal de origen.")]
        public int IdSucursalOrigen { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione la zona de destino.")]
        public int IdZonaDestino { get; set; }

        /// <summary>Opcional: dirección escrita del destino para que Google calcule mejor la ruta.</summary>
        [StringLength(200, ErrorMessage = "La dirección admite máximo 200 caracteres.")]
        public string DireccionDestino { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione el tipo de servicio.")]
        public int IdServicio { get; set; }

        [Range(0.01, 9999.99, ErrorMessage = "El peso debe estar entre 0.01 y 9999.99 kg.")]
        public decimal PesoKg { get; set; }

        /// <summary>Opcional. Si no se envía, se usa la fecha y hora actual del servidor.</summary>
        public DateTime? FechaRecepcion { get; set; }
    }

    public class CotizacionResultadoDto
    {
        public int? IdCotizacion { get; set; }
        public string SucursalOrigen { get; set; }
        public string ZonaDestino { get; set; }
        public string Servicio { get; set; }
        public decimal PesoKg { get; set; }

        public decimal? DistanciaKm { get; set; }
        public int? DuracionMinutos { get; set; }
        public string FuenteDistancia { get; set; }

        // Valores "congelados" que se usaron en el cálculo
        public decimal TarifaBase { get; set; }
        public decimal PrecioPorKg { get; set; }
        public decimal TarifaPorKm { get; set; }

        public decimal CostoBase { get; set; }
        public decimal CostoPeso { get; set; }
        public decimal CostoDistancia { get; set; }
        public decimal CostoTotal { get; set; }

        public DateTime FechaRecepcion { get; set; }
        public DateTime FechaEstimada { get; set; }
        public List<string> Explicacion { get; set; } = new List<string>();

        /// <summary>Enlace para ver la ruta en Google Maps (no requiere clave).</summary>
        public string UrlRuta { get; set; }

        // Datos internos para guardar la cotización
        public int IdSucursalOrigen { get; set; }
        public int IdZonaDestino { get; set; }
        public int IdServicio { get; set; }
        public string DireccionDestino { get; set; }
    }

    public class CotizacionHistorialDto
    {
        public int IdCotizacion { get; set; }
        public DateTime FechaCotizacion { get; set; }
        public string SucursalOrigen { get; set; }
        public string ZonaDestino { get; set; }
        public string Servicio { get; set; }
        public decimal PesoTotalKg { get; set; }
        public decimal? DistanciaKm { get; set; }
        public int? DuracionRutaMinutos { get; set; }
        public decimal CostoCalculado { get; set; }
        public DateTime FechaEntregaEstimada { get; set; }
        public string Usuario { get; set; }
    }

    // ===================== REPORTES =====================

    /// <summary>
    /// Formato genérico de reporte: título, columnas y filas.
    /// El mismo objeto se devuelve como JSON, se exporta a Excel y se exporta a PDF.
    /// </summary>
    public class ReporteDto
    {
        public string Titulo { get; set; }
        public string Descripcion { get; set; }
        public DateTime FechaGeneracion { get; set; } = DateTime.Now;
        public List<string> Columnas { get; set; } = new List<string>();

        /// <summary>Tipo de cada columna: texto, entero, decimal, moneda, porcentaje o fecha.</summary>
        public List<string> Tipos { get; set; } = new List<string>();

        public List<List<object>> Filas { get; set; } = new List<List<object>>();
        public List<string> Totales { get; set; } = new List<string>();
    }

    public class ReporteInfoDto
    {
        public string Clave { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public bool UsaFechas { get; set; }
        public bool UsaEstado { get; set; }
    }

    // ===================== NOTIFICACIONES =====================

    public class NotificacionDto
    {
        /// <summary>Atrasado, IntentoFallido, PendienteDespacho, Entregado, EfectivoPorLiquidar.</summary>
        public string Tipo { get; set; }

        /// <summary>peligro, advertencia, info o exito (para colorear la alerta).</summary>
        public string Nivel { get; set; }

        public string Titulo { get; set; }
        public string Mensaje { get; set; }
        public string Guia { get; set; }
        public int? IdEnvio { get; set; }
        public DateTime Fecha { get; set; }
    }

    // ===================== BITÁCORA =====================

    public class BitacoraDto
    {
        public int IdBitacora { get; set; }
        public string NombreUsuario { get; set; }
        public string NombreCompleto { get; set; }
        public string Accion { get; set; }
        public string TablaAfectada { get; set; }
        public string Detalle { get; set; }
        public DateTime FechaHora { get; set; }
    }

    // ===================== PANEL (DASHBOARD) =====================

    public class DashboardDto
    {
        public int EnviosHoy { get; set; }
        public int Pendientes { get; set; }
        public int EntregadosHoy { get; set; }
        public int IntentosFallidos { get; set; }
        public decimal IngresosMes { get; set; }
        public decimal EfectivoPorLiquidar { get; set; }
        public List<ConteoDto> PorEstado { get; set; } = new List<ConteoDto>();
    }
}
