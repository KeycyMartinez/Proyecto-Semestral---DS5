using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using EnviosExpress.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>FUNCIONALIDAD ESPECIAL: cotización inteligente (precio + fecha estimada con Google Maps).</summary>
    [Route("api/cotizaciones")]
    [Authorize]
    public class CotizacionesController : BaseApiController
    {
        private readonly CotizacionService cotizacion;
        private readonly CotizacionesRepository cotizaciones;
        private readonly BitacoraRepository bitacora;

        public CotizacionesController(CotizacionService cotizacion, CotizacionesRepository cotizaciones,
                                      BitacoraRepository bitacora)
        {
            this.cotizacion = cotizacion;
            this.cotizaciones = cotizaciones;
            this.bitacora = bitacora;
        }

        /// <summary>
        /// POST /api/cotizaciones/calcular
        /// Calcula precio y fecha estimada, y guarda la cotización con los valores usados.
        /// </summary>
        [HttpPost("calcular")]
        public async Task<ActionResult<CotizacionResultadoDto>> Calcular(CotizacionSolicitudDto dto)
        {
            DateTime recepcion = dto.FechaRecepcion ?? DateTime.Now;

            CotizacionResultadoDto resultado = await cotizacion.CalcularAsync(
                dto.IdSucursalOrigen, dto.IdZonaDestino, dto.DireccionDestino,
                dto.IdServicio, dto.PesoKg, recepcion, consultarRuta: true);

            resultado.IdCotizacion = await cotizaciones.GuardarAsync(resultado, IdUsuarioActual);

            await bitacora.RegistrarAsync(IdUsuarioActual, "Cotizar", "Cotizaciones",
                $"Cotización #{resultado.IdCotizacion}: {resultado.Servicio}, {resultado.PesoKg:N2} kg, " +
                $"${resultado.CostoTotal:N2}");

            return Ok(resultado);
        }

        /// <summary>GET /api/cotizaciones?cantidad=50 — últimas cotizaciones emitidas.</summary>
        [HttpGet]
        public async Task<ActionResult<List<CotizacionHistorialDto>>> Historial(int cantidad = 50)
        {
            cantidad = Math.Clamp(cantidad, 1, 200);
            return Ok(await cotizaciones.ListarAsync(cantidad));
        }
    }
}
