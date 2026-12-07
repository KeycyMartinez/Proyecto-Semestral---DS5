using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Repositories;
using EnviosExpress.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>
    /// Rastreo PÚBLICO por número de guía (sin iniciar sesión), para la página principal del sitio web.
    /// Por privacidad NO devuelve nombres, teléfonos, direcciones ni notas internas.
    /// </summary>
    [Route("api/rastreo")]
    [AllowAnonymous]
    public class RastreoController : BaseApiController
    {
        private readonly EnviosRepository envios;
        private readonly SeguimientoRepository seguimiento;
        private readonly TiempoEntregaService tiempoEntrega;

        public RastreoController(EnviosRepository envios, SeguimientoRepository seguimiento,
                                 TiempoEntregaService tiempoEntrega)
        {
            this.envios = envios;
            this.seguimiento = seguimiento;
            this.tiempoEntrega = tiempoEntrega;
        }

        /// <summary>GET /api/rastreo/EE-000007</summary>
        [HttpGet("{guia}")]
        public async Task<ActionResult<RastreoDto>> Rastrear(string guia)
        {
            string guiaNormalizada = Validaciones.NormalizarGuia(guia);
            EnvioDetalleDto envio = await envios.ObtenerPorGuiaAsync(guiaNormalizada);
            if (envio == null)
            {
                return NoEncontrado($"No encontramos ningún envío con la guía {guiaNormalizada}. Revise el número.");
            }

            RastreoDto rastreo = new RastreoDto
            {
                Guia = envio.Guia,
                EstadoActual = envio.EstadoActual,
                Servicio = envio.Servicio,
                SucursalOrigen = envio.SucursalOrigen,
                Destino = $"{envio.ZonaDestino}, {envio.Provincia}",
                FechaRegistro = envio.FechaRegistro,
                FechaEstimada = tiempoEntrega.FechaEstimadaDeEnvio(envio.FechaRegistro, envio.Servicio, envio.DiasEstimados),
                FechaEntrega = envio.FechaEntrega,
                NumPaquetes = envio.Paquetes.Count
            };

            foreach (MovimientoDto movimiento in await seguimiento.HistorialAsync(envio.IdEnvio))
            {
                rastreo.Historial.Add(new RastreoMovimientoDto
                {
                    FechaHora = movimiento.FechaHora,
                    Estado = movimiento.Estado,
                    Lugar = movimiento.Sucursal
                });
            }

            return Ok(rastreo);
        }
    }
}
