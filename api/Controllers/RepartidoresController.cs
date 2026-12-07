using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    [Route("api/repartidores")]
    [Authorize]
    public class RepartidoresController : BaseApiController
    {
        private readonly RepartidoresRepository repartidores;
        private readonly SucursalesRepository sucursales;
        private readonly BitacoraRepository bitacora;

        public RepartidoresController(RepartidoresRepository repartidores, SucursalesRepository sucursales,
                                      BitacoraRepository bitacora)
        {
            this.repartidores = repartidores;
            this.sucursales = sucursales;
            this.bitacora = bitacora;
        }

        [HttpGet]
        public async Task<ActionResult<List<RepartidorDto>>> Listar(bool soloActivos = false)
        {
            return Ok(await repartidores.ListarAsync(soloActivos));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<RepartidorDto>> Obtener(int id)
        {
            RepartidorDto repartidor = await repartidores.ObtenerAsync(id);
            return repartidor == null ? NoEncontrado("El repartidor no existe.") : Ok(repartidor);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Crear(RepartidorGuardarDto dto)
        {
            if (await sucursales.ObtenerAsync(dto.IdSucursal) == null)
            {
                return Invalido("La sucursal seleccionada no existe.");
            }

            int id = await repartidores.CrearAsync(dto);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Crear", "Repartidores",
                $"Repartidor {dto.Nombre} {dto.Apellido} ({dto.Cedula}) creado");

            return CreatedAtAction(nameof(Obtener), new { id }, new CreadoDto { Id = id, Mensaje = "Repartidor creado." });
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Actualizar(int id, RepartidorGuardarDto dto)
        {
            if (await sucursales.ObtenerAsync(dto.IdSucursal) == null)
            {
                return Invalido("La sucursal seleccionada no existe.");
            }

            if (!await repartidores.ActualizarAsync(id, dto))
            {
                return NoEncontrado("El repartidor no existe.");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "Repartidores",
                $"Repartidor {dto.Nombre} {dto.Apellido} ({dto.Cedula}) modificado");
            return Mensaje("Repartidor actualizado.");
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Eliminar(int id)
        {
            var resultado = await repartidores.EliminarAsync(id);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Eliminar", "Repartidores", $"Repartidor #{id}: {resultado}");
            return RespuestaEliminacion(resultado, "El repartidor");
        }
    }
}
