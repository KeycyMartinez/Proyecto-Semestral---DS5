using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>Alertas automáticas según el estado de los envíos (ver NotificacionesService).</summary>
    [Route("api/notificaciones")]
    [Authorize]
    public class NotificacionesController : BaseApiController
    {
        private readonly NotificacionesService notificaciones;

        public NotificacionesController(NotificacionesService notificaciones)
        {
            this.notificaciones = notificaciones;
        }

        /// <summary>GET /api/notificaciones — lista de alertas vigentes para el usuario conectado.</summary>
        [HttpGet]
        public async Task<ActionResult<List<NotificacionDto>>> Listar()
        {
            return Ok(await notificaciones.GenerarAsync(User.EsAdmin()));
        }
    }
}
