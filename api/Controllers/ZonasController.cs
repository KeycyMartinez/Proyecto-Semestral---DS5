using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>CRUD de zonas y su tarifa base. Consultar: cualquier usuario. Modificar: solo Admin.</summary>
    [Route("api/zonas")]
    [Authorize]
    public class ZonasController : BaseApiController
    {
        private readonly ZonasRepository zonas;
        private readonly BitacoraRepository bitacora;

        public ZonasController(ZonasRepository zonas, BitacoraRepository bitacora)
        {
            this.zonas = zonas;
            this.bitacora = bitacora;
        }

        /// <summary>GET /api/zonas?soloActivas=true</summary>
        [HttpGet]
        public async Task<ActionResult<List<ZonaDto>>> Listar(bool soloActivas = false)
        {
            return Ok(await zonas.ListarAsync(soloActivas));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ZonaDto>> Obtener(int id)
        {
            ZonaDto zona = await zonas.ObtenerAsync(id);
            return zona == null ? NoEncontrado("La zona no existe.") : Ok(zona);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Crear(ZonaGuardarDto dto)
        {
            int id = await zonas.CrearAsync(dto);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Crear", "Zonas",
                $"Zona {dto.Provincia} - {dto.Nombre} creada (tarifa ${dto.TarifaBase:N2})");

            return CreatedAtAction(nameof(Obtener), new { id }, new CreadoDto { Id = id, Mensaje = "Zona creada." });
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Actualizar(int id, ZonaGuardarDto dto)
        {
            if (!await zonas.ActualizarAsync(id, dto))
            {
                return NoEncontrado("La zona no existe.");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "Zonas",
                $"Zona {dto.Provincia} - {dto.Nombre} modificada (tarifa ${dto.TarifaBase:N2})");
            return Mensaje("Zona actualizada.");
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Eliminar(int id)
        {
            var resultado = await zonas.EliminarAsync(id);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Eliminar", "Zonas", $"Zona #{id}: {resultado}");
            return RespuestaEliminacion(resultado, "La zona");
        }
    }
}
