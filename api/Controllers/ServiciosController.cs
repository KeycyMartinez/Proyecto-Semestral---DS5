using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>CRUD de tipos de servicio (Estándar, Express, Mismo día).</summary>
    [Route("api/servicios")]
    [Authorize]
    public class ServiciosController : BaseApiController
    {
        private readonly ServiciosRepository servicios;
        private readonly BitacoraRepository bitacora;

        public ServiciosController(ServiciosRepository servicios, BitacoraRepository bitacora)
        {
            this.servicios = servicios;
            this.bitacora = bitacora;
        }

        [HttpGet]
        public async Task<ActionResult<List<ServicioDto>>> Listar(bool soloActivos = false)
        {
            return Ok(await servicios.ListarAsync(soloActivos));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ServicioDto>> Obtener(int id)
        {
            ServicioDto servicio = await servicios.ObtenerAsync(id);
            return servicio == null ? NoEncontrado("El servicio no existe.") : Ok(servicio);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Crear(ServicioGuardarDto dto)
        {
            int id = await servicios.CrearAsync(dto);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Crear", "TiposServicio",
                $"Servicio {dto.Nombre} creado (${dto.PrecioPorKg:N2}/kg, {dto.DiasEstimados} días)");

            return CreatedAtAction(nameof(Obtener), new { id }, new CreadoDto { Id = id, Mensaje = "Servicio creado." });
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Actualizar(int id, ServicioGuardarDto dto)
        {
            if (!await servicios.ActualizarAsync(id, dto))
            {
                return NoEncontrado("El servicio no existe.");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "TiposServicio",
                $"Servicio {dto.Nombre} modificado (${dto.PrecioPorKg:N2}/kg, {dto.DiasEstimados} días)");
            return Mensaje("Servicio actualizado.");
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Eliminar(int id)
        {
            var resultado = await servicios.EliminarAsync(id);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Eliminar", "TiposServicio", $"Servicio #{id}: {resultado}");
            return RespuestaEliminacion(resultado, "El servicio");
        }
    }
}
