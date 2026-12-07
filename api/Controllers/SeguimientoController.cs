using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Repositories;
using EnviosExpress.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>Seguimiento por guía y registro de movimientos (cambios de estado).</summary>
    [Route("api/seguimiento")]
    [Authorize]
    public class SeguimientoController : BaseApiController
    {
        private readonly EnviosRepository envios;
        private readonly SeguimientoRepository seguimiento;
        private readonly RepartidoresRepository repartidores;
        private readonly TiempoEntregaService tiempoEntrega;
        private readonly BitacoraRepository bitacora;

        public SeguimientoController(EnviosRepository envios, SeguimientoRepository seguimiento,
                                     RepartidoresRepository repartidores, TiempoEntregaService tiempoEntrega,
                                     BitacoraRepository bitacora)
        {
            this.envios = envios;
            this.seguimiento = seguimiento;
            this.repartidores = repartidores;
            this.tiempoEntrega = tiempoEntrega;
            this.bitacora = bitacora;
        }

        /// <summary>GET /api/seguimiento/EE-000007 — datos del envío + historial completo.</summary>
        [HttpGet("{guia}")]
        public async Task<ActionResult<SeguimientoDto>> Consultar(string guia)
        {
            string guiaNormalizada = Validaciones.NormalizarGuia(guia);
            EnvioDetalleDto envio = await envios.ObtenerPorGuiaAsync(guiaNormalizada);
            if (envio == null)
            {
                return NoEncontrado($"No existe ningún envío con la guía {guiaNormalizada}.");
            }

            envio.FechaEstimada = tiempoEntrega.FechaEstimadaDeEnvio(envio.FechaRegistro, envio.Servicio, envio.DiasEstimados);
            envio.EstadosSiguientes = EstadosEnvio.Siguientes(envio.EstadoActual);

            return Ok(new SeguimientoDto
            {
                Envio = envio,
                Historial = await seguimiento.HistorialAsync(envio.IdEnvio)
            });
        }

        /// <summary>
        /// POST /api/seguimiento — registra un movimiento. Reglas (las mismas de frmSeguimiento):
        ///  - Solo transiciones permitidas.
        ///  - "En reparto" exige repartidor activo.
        ///  - "Intento fallido" exige nota.
        ///  - Si otro empleado cambió el estado antes, responde 409.
        /// </summary>
        [HttpPost]
        public async Task<ActionResult> Registrar(MovimientoNuevoDto dto)
        {
            EnvioDetalleDto envio = await envios.ObtenerPorIdAsync(dto.IdEnvio);
            if (envio == null)
            {
                return NoEncontrado("El envío no existe.");
            }

            if (envio.EstadoActual != dto.EstadoAnterior)
            {
                return Conflicto($"El estado del envío cambió mientras lo editaba (ahora está \"{envio.EstadoActual}\"). " +
                                 "Búsquelo de nuevo.");
            }

            List<string> permitidos = EstadosEnvio.Siguientes(envio.EstadoActual);
            if (!permitidos.Contains(dto.EstadoNuevo))
            {
                string opciones = permitidos.Count == 0 ? "ninguno (estado final)" : string.Join(", ", permitidos);
                return Invalido($"No se puede pasar de \"{envio.EstadoActual}\" a \"{dto.EstadoNuevo}\". Permitidos: {opciones}.");
            }

            int? idRepartidor = null;
            if (dto.EstadoNuevo == EstadosEnvio.EnReparto)
            {
                if (!dto.IdRepartidor.HasValue)
                {
                    return Invalido("Seleccione el repartidor que hará la entrega.");
                }

                RepartidorDto repartidor = await repartidores.ObtenerAsync(dto.IdRepartidor.Value);
                if (repartidor == null || !repartidor.Activo)
                {
                    return Invalido("El repartidor no existe o está inactivo.");
                }
                idRepartidor = repartidor.IdRepartidor;
            }

            if (dto.EstadoNuevo == EstadosEnvio.IntentoFallido && string.IsNullOrWhiteSpace(dto.Nota))
            {
                return Invalido("Escriba el motivo del intento fallido en la nota.");
            }

            int? idSucursal = EstadosEnvio.SucursalDelMovimiento(dto.EstadoNuevo, envio.IdSucursalOrigen, envio.IdSucursalDestino);

            bool registrado = await seguimiento.RegistrarMovimientoAsync(
                envio.IdEnvio, dto.EstadoAnterior, dto.EstadoNuevo, idSucursal, idRepartidor, dto.Nota, IdUsuarioActual);

            if (!registrado)
            {
                return Conflicto("El estado del envío cambió mientras lo editaba. Búsquelo de nuevo.");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "Envios",
                $"Envío {envio.Guia} cambió de {dto.EstadoAnterior} a {dto.EstadoNuevo}");

            string mensaje = $"Movimiento registrado: {dto.EstadoNuevo}.";
            if (dto.EstadoNuevo == EstadosEnvio.Entregado && envio.MontoContraEntrega > 0)
            {
                mensaje += $" El repartidor debe liquidar ${envio.MontoContraEntrega:N2} de contra entrega.";
            }
            return Mensaje(mensaje);
        }
    }
}
