using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>CRUD de destinatarios. Disponible para Admin y Operador.</summary>
    [Route("api/destinatarios")]
    [Authorize]
    public class DestinatariosController : BaseApiController
    {
        private readonly DestinatariosRepository destinatarios;
        private readonly ZonasRepository zonas;
        private readonly BitacoraRepository bitacora;

        public DestinatariosController(DestinatariosRepository destinatarios, ZonasRepository zonas,
                                       BitacoraRepository bitacora)
        {
            this.destinatarios = destinatarios;
            this.zonas = zonas;
            this.bitacora = bitacora;
        }

        [HttpGet]
        public async Task<ActionResult<List<DestinatarioDto>>> Listar(string filtro = "", bool soloActivos = false)
        {
            return Ok(await destinatarios.ListarAsync(filtro, soloActivos));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<DestinatarioDto>> Obtener(int id)
        {
            DestinatarioDto destinatario = await destinatarios.ObtenerAsync(id);
            return destinatario == null ? NoEncontrado("El destinatario no existe.") : Ok(destinatario);
        }

        [HttpPost]
        public async Task<ActionResult> Crear(DestinatarioGuardarDto dto)
        {
            if (await zonas.ObtenerAsync(dto.IdZona) == null)
            {
                return Invalido("La zona seleccionada no existe.");
            }

            int id = await destinatarios.CrearAsync(dto);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Crear", "Destinatarios",
                $"Destinatario {dto.Nombre.Trim()} {dto.Apellido.Trim()} creado");

            return CreatedAtAction(nameof(Obtener), new { id }, new CreadoDto { Id = id, Mensaje = "Destinatario guardado." });
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult> Actualizar(int id, DestinatarioGuardarDto dto)
        {
            if (await zonas.ObtenerAsync(dto.IdZona) == null)
            {
                return Invalido("La zona seleccionada no existe.");
            }

            if (!await destinatarios.ActualizarAsync(id, dto))
            {
                return NoEncontrado("El destinatario no existe.");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "Destinatarios",
                $"Destinatario {dto.Nombre.Trim()} {dto.Apellido.Trim()} modificado");
            return Mensaje("Destinatario actualizado.");
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Eliminar(int id)
        {
            DestinatarioDto destinatario = await destinatarios.ObtenerAsync(id);
            var resultado = await destinatarios.EliminarAsync(id);

            if (destinatario != null)
            {
                await bitacora.RegistrarAsync(IdUsuarioActual, "Eliminar", "Destinatarios",
                    $"Destinatario {destinatario.Nombre} {destinatario.Apellido}: {resultado}");
            }

            return RespuestaEliminacion(resultado, "El destinatario");
        }
    }
}
