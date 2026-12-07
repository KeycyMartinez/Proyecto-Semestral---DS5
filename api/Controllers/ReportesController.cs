using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using EnviosExpress.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>
    /// Reportes exportables. Cada reporte se pide con ?formato=json (ver en pantalla),
    /// ?formato=excel (descarga .xlsx) o ?formato=pdf (descarga .pdf).
    /// Si no se envían fechas, se usan los últimos 30 días.
    /// </summary>
    [Route("api/reportes")]
    [Authorize]
    public class ReportesController : BaseApiController
    {
        private readonly ReportesRepository reportes;
        private readonly ExportadorReportes exportador;
        private readonly BitacoraRepository bitacora;

        public ReportesController(ReportesRepository reportes, ExportadorReportes exportador, BitacoraRepository bitacora)
        {
            this.reportes = reportes;
            this.exportador = exportador;
            this.bitacora = bitacora;
        }

        /// <summary>GET /api/reportes — catálogo de reportes (los clientes llenan su combo con esto).</summary>
        [HttpGet]
        public ActionResult<List<ReporteInfoDto>> Catalogo()
        {
            return Ok(new List<ReporteInfoDto>
            {
                new ReporteInfoDto { Clave = "envios-periodo", Nombre = "1. Envíos realizados por período",
                    Descripcion = "Detalle de envíos registrados entre dos fechas (filtro opcional por estado).",
                    UsaFechas = true, UsaEstado = true },
                new ReporteInfoDto { Clave = "estados", Nombre = "2. Envíos pendientes y entregados por estado",
                    Descripcion = "Cantidad, porcentaje y monto por estado.", UsaFechas = true },
                new ReporteInfoDto { Clave = "clientes", Nombre = "3. Envíos y paquetes por cliente",
                    Descripcion = "Envíos, paquetes, peso y monto por remitente.", UsaFechas = true },
                new ReporteInfoDto { Clave = "ingresos-sucursal", Nombre = "4. Ingresos por sucursal",
                    Descripcion = "Ingresos y promedio por sucursal de origen.", UsaFechas = true },
                new ReporteInfoDto { Clave = "zonas", Nombre = "5. Envíos por zona de destino",
                    Descripcion = "Envíos, entregados y pendientes por zona.", UsaFechas = true },
                new ReporteInfoDto { Clave = "efectivo", Nombre = "6. Efectivo por liquidar (extra)",
                    Descripcion = "Contra entrega cobrada que cada repartidor debe entregar." }
            });
        }

        [HttpGet("envios-periodo")]
        public async Task<IActionResult> EnviosPorPeriodo(DateTime? desde, DateTime? hasta, string estado = null,
                                                          string formato = "json")
        {
            if (!RangoValido(desde, hasta, out DateTime inicio, out DateTime fin, out ActionResult error)) return error;
            return await Responder(await reportes.EnviosPorPeriodoAsync(inicio, fin, estado), formato, "EnviosPorPeriodo");
        }

        [HttpGet("estados")]
        public async Task<IActionResult> EnviosPorEstado(DateTime? desde, DateTime? hasta, string formato = "json")
        {
            if (!RangoValido(desde, hasta, out DateTime inicio, out DateTime fin, out ActionResult error)) return error;
            return await Responder(await reportes.EnviosPorEstadoAsync(inicio, fin), formato, "EnviosPorEstado");
        }

        [HttpGet("clientes")]
        public async Task<IActionResult> EnviosPorCliente(DateTime? desde, DateTime? hasta, string formato = "json")
        {
            if (!RangoValido(desde, hasta, out DateTime inicio, out DateTime fin, out ActionResult error)) return error;
            return await Responder(await reportes.EnviosPorClienteAsync(inicio, fin), formato, "EnviosPorCliente");
        }

        [HttpGet("ingresos-sucursal")]
        public async Task<IActionResult> IngresosPorSucursal(DateTime? desde, DateTime? hasta, string formato = "json")
        {
            if (!RangoValido(desde, hasta, out DateTime inicio, out DateTime fin, out ActionResult error)) return error;
            return await Responder(await reportes.IngresosPorSucursalAsync(inicio, fin), formato, "IngresosPorSucursal");
        }

        [HttpGet("zonas")]
        public async Task<IActionResult> EnviosPorZona(DateTime? desde, DateTime? hasta, string formato = "json")
        {
            if (!RangoValido(desde, hasta, out DateTime inicio, out DateTime fin, out ActionResult error)) return error;
            return await Responder(await reportes.EnviosPorZonaAsync(inicio, fin), formato, "EnviosPorZona");
        }

        [HttpGet("efectivo")]
        public async Task<IActionResult> EfectivoPorLiquidar(string formato = "json")
        {
            return await Responder(await reportes.EfectivoPorLiquidarAsync(), formato, "EfectivoPorLiquidar");
        }

        // ----------------------------------------------------------------

        /// <summary>Convierte las fechas recibidas en [inicio, fin) y valida que tengan sentido.</summary>
        private bool RangoValido(DateTime? desde, DateTime? hasta, out DateTime inicio, out DateTime finExclusivo,
                                 out ActionResult error)
        {
            DateTime fin = (hasta ?? DateTime.Today).Date;
            inicio = (desde ?? fin.AddDays(-30)).Date;
            finExclusivo = fin.AddDays(1);   // incluye todo el día "hasta"
            error = null;

            if (inicio > fin)
            {
                error = Invalido("La fecha de inicio no puede ser mayor que la fecha final.");
                return false;
            }
            return true;
        }

        /// <summary>Devuelve el reporte como JSON, Excel o PDF según el parámetro "formato".</summary>
        private async Task<IActionResult> Responder(ReporteDto reporte, string formato, string nombreArchivo)
        {
            string archivo = $"{nombreArchivo}_{DateTime.Now:yyyyMMdd_HHmm}";

            switch ((formato ?? "json").Trim().ToLowerInvariant())
            {
                case "excel":
                case "xlsx":
                    await bitacora.RegistrarAsync(IdUsuarioActual, "Exportar", "Reportes", $"{reporte.Titulo} (Excel)");
                    return File(exportador.AExcel(reporte),
                                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                                archivo + ".xlsx");

                case "pdf":
                    await bitacora.RegistrarAsync(IdUsuarioActual, "Exportar", "Reportes", $"{reporte.Titulo} (PDF)");
                    return File(exportador.APdf(reporte), "application/pdf", archivo + ".pdf");

                default:
                    return Ok(reporte);
            }
        }
    }
}
