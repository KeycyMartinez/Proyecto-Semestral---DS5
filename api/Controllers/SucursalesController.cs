using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    [Route("api/sucursales")]
    [Authorize]
    public class SucursalesController : BaseApiController
    {
        private readonly SucursalesRepository sucursales;
        private readonly ZonasRepository zonas;
        private readonly BitacoraRepository bitacora;

        public SucursalesController(SucursalesRepository sucursales, ZonasRepository zonas, BitacoraRepository bitacora)
        {
            this.sucursales = sucursales;
            this.zonas = zonas;
            this.bitacora = bitacora;
        }

        [HttpGet]
        public async Task<ActionResult<List<SucursalDto>>> Listar(bool soloActivas = false)
        {
            return Ok(await sucursales.ListarAsync(soloActivas));
        }

        [HttpGet("publicas")]
        [AllowAnonymous]
        public async Task<ActionResult<List<SucursalPublicaDto>>> ListarPublicas()
        {
            List<SucursalDto> activas = await sucursales.ListarAsync(soloActivas: true);
            List<SucursalPublicaDto> publicas = activas.Select(s => new SucursalPublicaDto
            {
                Nombre = s.Nombre,
                Provincia = s.Provincia,
                Direccion = s.Direccion,
                Telefono = s.Telefono
            }).ToList();

            return Ok(publicas);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<SucursalDto>> Obtener(int id)
        {
            SucursalDto sucursal = await sucursales.ObtenerAsync(id);
            return sucursal == null ? NoEncontrado("La sucursal no existe.") : Ok(sucursal);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Crear(SucursalGuardarDto dto)
        {
            if (await zonas.ObtenerAsync(dto.IdZona) == null)
            {
                return Invalido("La zona seleccionada no existe.");
            }

            int id = await sucursales.CrearAsync(dto);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Crear", "Sucursales", $"Sucursal {dto.Nombre} creada");

            return CreatedAtAction(nameof(Obtener), new { id }, new CreadoDto { Id = id, Mensaje = "Sucursal creada." });
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Actualizar(int id, SucursalGuardarDto dto)
        {
            if (await zonas.ObtenerAsync(dto.IdZona) == null)
            {
                return Invalido("La zona seleccionada no existe.");
            }

            if (!await sucursales.ActualizarAsync(id, dto))
            {
                return NoEncontrado("La sucursal no existe.");
            }

            await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "Sucursales", $"Sucursal {dto.Nombre} modificada");
            return Mensaje("Sucursal actualizada.");
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Eliminar(int id)
        {
            var resultado = await sucursales.EliminarAsync(id);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Eliminar", "Sucursales", $"Sucursal #{id}: {resultado}");
            return RespuestaEliminacion(resultado, "La sucursal");
        }
    }
}
