using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>CRUD de remitentes (clientes que envían). Disponible para Admin y Operador.</summary>
    [Route("api/remitentes")]
    [Authorize]
    public class RemitentesController : BaseApiController
    {
        private readonly RemitentesRepository remitentes;
        private readonly BitacoraRepository bitacora;

        public RemitentesController(RemitentesRepository remitentes, BitacoraRepository bitacora)
        {
            this.remitentes = remitentes;
            this.bitacora = bitacora;
        }

        /// <summary>GET /api/remitentes?filtro=ana&amp;soloActivos=true</summary>
        [HttpGet]
        public async Task<ActionResult<List<RemitenteDto>>> Listar(string filtro = "", bool soloActivos = false)
        {
            return Ok(await remitentes.ListarAsync(filtro, soloActivos));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<RemitenteDto>> Obtener(int id)
        {
            RemitenteDto remitente = await remitentes.ObtenerAsync(id);
            return remitente == null ? NoEncontrado("El remitente no existe.") : Ok(remitente);
        }

        [HttpPost]
        public async Task<ActionResult> Crear(RemitenteGuardarDto dto)
        {
            if (!Validaciones.CorreoValido(dto.Correo))
            {
                return Invalido("El correo no tiene un formato válido.");
            }

            int id = await remitentes.CrearAsync(dto);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Crear", "Remitentes", $"Remitente {dto.Cedula.Trim()} creado");

            return CreatedAtAction(nameof(Obtener), new { id }, new CreadoDto { Id = id, Mensaje = "Remitente guardado." });
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult> Actualizar(int id, RemitenteGuardarDto dto)
        {
            if (!Validaciones.CorreoValido(dto.Correo))
            {
                return Invalido("El correo no tiene un formato válido.");
            }

            if (!await remitentes.ActualizarAsync(id, dto))
            {
                return NoEncontrado("El remitente no existe.");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "Remitentes", $"Remitente {dto.Cedula.Trim()} modificado");
            return Mensaje("Remitente actualizado.");
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Eliminar(int id)
        {
            RemitenteDto remitente = await remitentes.ObtenerAsync(id);
            var resultado = await remitentes.EliminarAsync(id);

            if (remitente != null)
            {
                await bitacora.RegistrarAsync(IdUsuarioActual, "Eliminar", "Remitentes",
                    $"Remitente {remitente.Cedula}: {resultado}");
            }

            return RespuestaEliminacion(resultado, "El remitente");
        }
    }
}
