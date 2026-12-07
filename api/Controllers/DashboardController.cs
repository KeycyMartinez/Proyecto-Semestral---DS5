using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>Indicadores del panel principal (envíos de hoy, pendientes, ingresos del mes...).</summary>
    [Route("api/dashboard")]
    [Authorize]
    public class DashboardController : BaseApiController
    {
        private readonly ReportesRepository reportes;

        public DashboardController(ReportesRepository reportes)
        {
            this.reportes = reportes;
        }

        [HttpGet]
        public async Task<ActionResult<DashboardDto>> Obtener()
        {
            return Ok(await reportes.ObtenerResumenAsync());
        }
    }
}
