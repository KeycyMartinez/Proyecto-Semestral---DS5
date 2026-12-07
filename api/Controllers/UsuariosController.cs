using EnviosExpress.API.Dtos;
using EnviosExpress.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>CRUD de usuarios del sistema. Solo el rol Admin.</summary>
    [Route("api/usuarios")]
    [Authorize(Roles = "Admin")]
    public class UsuariosController : BaseApiController
    {
        private readonly UsuariosRepository usuarios;
        private readonly BitacoraRepository bitacora;

        public UsuariosController(UsuariosRepository usuarios, BitacoraRepository bitacora)
        {
            this.usuarios = usuarios;
            this.bitacora = bitacora;
        }

        [HttpGet]
        public async Task<ActionResult<List<UsuarioDto>>> Listar(string filtro = "")
        {
            return Ok(await usuarios.ListarAsync(filtro));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<UsuarioDto>> Obtener(int id)
        {
            UsuarioDto usuario = await usuarios.ObtenerAsync(id);
            return usuario == null ? NoEncontrado("El usuario no existe.") : Ok(usuario);
        }

        [HttpPost]
        public async Task<ActionResult> Crear(UsuarioGuardarDto dto)
        {
            if (string.IsNullOrEmpty(dto.Contrasena))
            {
                return Invalido("Escriba una contraseña para el nuevo usuario.");
            }
            if (dto.Contrasena.Length < 6)
            {
                return Invalido("La contraseña debe tener al menos 6 caracteres.");
            }

            int id = await usuarios.CrearAsync(dto);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Crear", "Usuarios",
                $"Usuario {dto.NombreUsuario.Trim()} creado con rol {dto.Rol}");

            return CreatedAtAction(nameof(Obtener), new { id }, new CreadoDto { Id = id, Mensaje = "Usuario registrado." });
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult> Actualizar(int id, UsuarioGuardarDto dto)
        {
            // Contraseña vacía = conservar la actual. Si se escribe, mínimo 6 caracteres.
            if (!string.IsNullOrEmpty(dto.Contrasena) && dto.Contrasena.Length < 6)
            {
                return Invalido("La contraseña debe tener al menos 6 caracteres.");
            }

            // Mismas reglas que frmUsuarios: un administrador no puede bloquearse a sí mismo
            if (id == IdUsuarioActual)
            {
                if (!dto.Activo)
                {
                    return Invalido("No puede desactivar su propia cuenta.");
                }
                if (dto.Rol != "Admin")
                {
                    return Invalido("No puede quitarse a sí mismo el rol de Admin.");
                }
            }

            if (!await usuarios.ActualizarAsync(id, dto))
            {
                return NoEncontrado("El usuario no existe.");
            }

            bool cambioContrasena = !string.IsNullOrEmpty(dto.Contrasena);
            await bitacora.RegistrarAsync(IdUsuarioActual, "Editar", "Usuarios",
                $"Usuario {dto.NombreUsuario.Trim()} modificado" + (cambioContrasena ? " (cambio de contraseña)" : ""));

            return Mensaje("Usuario actualizado.");
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Eliminar(int id)
        {
            if (id == IdUsuarioActual)
            {
                return Invalido("No puede eliminar su propia cuenta.");
            }

            UsuarioDto usuario = await usuarios.ObtenerAsync(id);
            var resultado = await usuarios.EliminarAsync(id);

            if (usuario != null)
            {
                await bitacora.RegistrarAsync(IdUsuarioActual, "Eliminar", "Usuarios",
                    $"Usuario {usuario.NombreUsuario}: {resultado}");
            }

            return RespuestaEliminacion(resultado, "El usuario");
        }
    }
}
