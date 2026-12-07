using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Repositories;
using EnviosExpress.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace EnviosExpress.API.Controllers
{
    /// <summary>
    /// Envíos: listar, consultar, registrar (con paquetes), editar, cancelar y liquidar efectivo.
    /// Un envío NO se borra: se cancela (queda en el historial).
    /// </summary>
    [Route("api/envios")]
    [Authorize]
    public class EnviosController : BaseApiController
    {
        private readonly EnviosRepository envios;
        private readonly SeguimientoRepository seguimiento;
        private readonly RemitentesRepository remitentes;
        private readonly DestinatariosRepository destinatarios;
        private readonly SucursalesRepository sucursales;
        private readonly CotizacionService cotizacion;
        private readonly TiempoEntregaService tiempoEntrega;
        private readonly BitacoraRepository bitacora;
        private readonly PoliticasEnvio politicas;

        public EnviosController(EnviosRepository envios, SeguimientoRepository seguimiento,
                                RemitentesRepository remitentes, DestinatariosRepository destinatarios,
                                SucursalesRepository sucursales, CotizacionService cotizacion,
                                TiempoEntregaService tiempoEntrega, BitacoraRepository bitacora,
                                IOptions<PoliticasEnvio> opciones)
        {
            this.envios = envios;
            this.seguimiento = seguimiento;
            this.remitentes = remitentes;
            this.destinatarios = destinatarios;
            this.sucursales = sucursales;
            this.cotizacion = cotizacion;
            this.tiempoEntrega = tiempoEntrega;
            this.bitacora = bitacora;
            politicas = opciones.Value;
        }

        /// <summary>GET /api/envios?filtro=&amp;estado=&amp;desde=2026-11-01&amp;hasta=2026-12-31</summary>
        [HttpGet]
        public async Task<ActionResult<List<EnvioResumenDto>>> Listar(string filtro = "", string estado = null,
                                                                       DateTime? desde = null, DateTime? hasta = null)
        {
            return Ok(await envios.ListarAsync(filtro, estado, desde, hasta));
        }

        /// <summary>GET /api/envios/estados — los 8 estados válidos (para llenar combos).</summary>
        [HttpGet("estados")]
        public ActionResult<string[]> Estados()
        {
            return Ok(EstadosEnvio.Todos);
        }

        /// <summary>GET /api/envios/por-liquidar — entregas con contra entrega pendiente de liquidar.</summary>
        [HttpGet("por-liquidar")]
        public async Task<ActionResult<List<EnvioResumenDto>>> PorLiquidar()
        {
            return Ok(await envios.ListarPorLiquidarAsync());
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EnvioDetalleDto>> Obtener(int id)
        {
            EnvioDetalleDto envio = await envios.ObtenerPorIdAsync(id);
            if (envio == null)
            {
                return NoEncontrado("El envío no existe.");
            }
            return Ok(Completar(envio));
        }

        /// <summary>GET /api/envios/guia/EE-000007 (también acepta "7")</summary>
        [HttpGet("guia/{guia}")]
        public async Task<ActionResult<EnvioDetalleDto>> ObtenerPorGuia(string guia)
        {
            string guiaNormalizada = Validaciones.NormalizarGuia(guia);
            EnvioDetalleDto envio = await envios.ObtenerPorGuiaAsync(guiaNormalizada);
            if (envio == null)
            {
                return NoEncontrado($"No existe ningún envío con la guía {guiaNormalizada}.");
            }
            return Ok(Completar(envio));
        }

        /// <summary>GET /api/envios/5/historial — movimientos del envío.</summary>
        [HttpGet("{id:int}/historial")]
        public async Task<ActionResult<List<MovimientoDto>>> Historial(int id)
        {
            return Ok(await seguimiento.HistorialAsync(id));
        }

        /// <summary>
        /// POST /api/envios — registra un envío con sus paquetes.
        /// El costo lo calcula la API (no se confía en el valor que mande el cliente).
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<EnvioCreadoDto>> Crear(EnvioCrearDto dto)
        {
            if (dto.Paquetes == null || dto.Paquetes.Count == 0)
            {
                return Invalido("Agregue al menos un paquete al envío.");
            }

            RemitenteDto remitente = await remitentes.ObtenerAsync(dto.IdRemitente);
            if (remitente == null || !remitente.Activo)
            {
                return Invalido("El remitente no existe o está inactivo.");
            }

            DestinatarioDto destinatario = await destinatarios.ObtenerAsync(dto.IdDestinatario);
            if (destinatario == null || !destinatario.Activo)
            {
                return Invalido("El destinatario no existe o está inactivo.");
            }

            SucursalDto sucursalDestino = await sucursales.ObtenerAsync(dto.IdSucursalDestino);
            if (sucursalDestino == null || !sucursalDestino.Activa)
            {
                return Invalido("La sucursal de destino no existe o está inactiva.");
            }

            // Mismo cálculo que la cotización (zona del destinatario + peso total + servicio [+ km])
            decimal pesoTotal = dto.Paquetes.Sum(paquete => paquete.PesoKg);
            bool consultarRuta = politicas.TarifaPorKm > 0;   // Google solo hace falta si se cobra por km

            CotizacionResultadoDto calculo = await cotizacion.CalcularAsync(
                dto.IdSucursalOrigen, destinatario.IdZona, destinatario.DireccionExacta,
                dto.IdServicio, pesoTotal, DateTime.Now, consultarRuta);

            EnvioCreadoDto creado = await envios.CrearAsync(dto, calculo.CostoTotal, IdUsuarioActual);
            creado.FechaEstimada = calculo.FechaEstimada;
            creado.Explicacion = calculo.Explicacion;

            await bitacora.RegistrarAsync(IdUsuarioActual, "Crear", "Envios",
                $"Envío {creado.Guia} registrado (${creado.CostoEnvio:N2}, {dto.Paquetes.Count} paquete(s))");

            return CreatedAtAction(nameof(Obtener), new { id = creado.IdEnvio }, creado);
        }

        /// <summary>PUT /api/envios/5 — cambia contra entrega y observaciones (solo si está Registrado).</summary>
        [HttpPut("{id:int}")]
        public async Task<ActionResult> Editar(int id, EnvioEditarDto dto)
        {
            if (await envios.ActualizarAsync(id, dto))
            {
                EnvioDetalleDto envio = await envios.ObtenerPorIdAsync(id);
                await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "Envios",
                    $"Envío {envio?.Guia}: contra entrega ${dto.MontoContraEntrega:N2} / observaciones");
                return Mensaje("Envío actualizado.");
            }

            return await envios.ObtenerPorIdAsync(id) == null
                ? NoEncontrado("El envío no existe.")
                : Conflicto("Solo se puede editar un envío mientras está en estado \"Registrado\".");
        }

        /// <summary>DELETE /api/envios/5 — CANCELA el envío (no lo borra). Solo si está Registrado.</summary>
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Cancelar(int id)
        {
            EnvioDetalleDto envio = await envios.ObtenerPorIdAsync(id);
            if (envio == null)
            {
                return NoEncontrado("El envío no existe.");
            }

            if (!await envios.CancelarAsync(id, IdUsuarioActual))
            {
                return Conflicto("Solo se pueden cancelar envíos en estado \"Registrado\".");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Cancelar", "Envios", $"Envío {envio.Guia} cancelado");
            return Mensaje($"Envío {envio.Guia} cancelado.");
        }

        /// <summary>POST /api/envios/5/liquidar — el repartidor entregó el efectivo cobrado. Solo Admin.</summary>
        [HttpPost("{id:int}/liquidar")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> LiquidarEfectivo(int id)
        {
            EnvioDetalleDto envio = await envios.ObtenerPorIdAsync(id);
            if (envio == null)
            {
                return NoEncontrado("El envío no existe.");
            }

            if (!await envios.LiquidarEfectivoAsync(id))
            {
                return Conflicto("El envío no tiene efectivo contra entrega pendiente de liquidar.");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Liquidar", "Envios",
                $"Envío {envio.Guia}: liquidado ${envio.MontoContraEntrega:N2} ({envio.Repartidor})");
            return Mensaje($"Efectivo de {envio.Guia} liquidado (${envio.MontoContraEntrega:N2}).");
        }

        /// <summary>Agrega la fecha estimada y los próximos estados permitidos.</summary>
        private EnvioDetalleDto Completar(EnvioDetalleDto envio)
        {
            envio.FechaEstimada = tiempoEntrega.FechaEstimadaDeEnvio(envio.FechaRegistro, envio.Servicio, envio.DiasEstimados);
            envio.EstadosSiguientes = EstadosEnvio.Siguientes(envio.EstadoActual);
            return envio;
        }
    }
}
