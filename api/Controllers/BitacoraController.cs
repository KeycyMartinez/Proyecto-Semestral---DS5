using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>Consulta de la bitácora (solo lectura). Solo Admin.</summary>
    [Route("api/bitacora")]
    [Authorize(Roles = "Admin")]
    public class BitacoraController : BaseApiController
    {
        private readonly BitacoraRepository bitacora;

        public BitacoraController(BitacoraRepository bitacora)
        {
            this.bitacora = bitacora;
        }

        /// <summary>GET /api/bitacora?usuario=admin&amp;accion=Login&amp;desde=2026-11-01&amp;hasta=2026-12-31</summary>
        [HttpGet]
        public async Task<ActionResult<List<BitacoraDto>>> Consultar(string usuario = null, string accion = null,
                                                                      DateTime? desde = null, DateTime? hasta = null)
        {
            if (desde.HasValue && hasta.HasValue && desde.Value.Date > hasta.Value.Date)
            {
                return Invalido("La fecha de inicio no puede ser mayor que la fecha final.");
            }
            return Ok(await bitacora.ConsultarAsync(usuario, accion, desde, hasta));
        }
    }
}
