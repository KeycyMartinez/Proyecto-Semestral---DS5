using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using Microsoft.AspNetCore.Mvc;

namespace EnviosExpress.API.Controllers
{
    /// <summary>
    /// Clase base de los controladores: métodos cortos para responder siempre
    /// con el mismo formato { "Mensaje": "..." } y saber quién está conectado.
    /// </summary>
    [ApiController]
    public abstract class BaseApiController : ControllerBase
    {
        /// <summary>Id del usuario que viene en el token (reemplaza a Sesion.IdUsuario).</summary>
        protected int IdUsuarioActual => User.IdUsuario();

        protected ActionResult Mensaje(string texto) => Ok(new MensajeDto(texto));

        protected ActionResult NoEncontrado(string texto) => NotFound(new MensajeDto(texto));

        protected ActionResult Invalido(string texto) => BadRequest(new MensajeDto(texto));

        protected ActionResult Conflicto(string texto) => Conflict(new MensajeDto(texto));

        /// <summary>"Escritorio", "Web" u otro: lo envía cada cliente en el encabezado X-Cliente.</summary>
        protected string OrigenCliente()
        {
            string origen = Request.Headers["X-Cliente"].ToString();
            return string.IsNullOrWhiteSpace(origen) ? "API" : origen;
        }

        /// <summary>Respuesta estándar después de intentar eliminar un registro.</summary>
        protected ActionResult RespuestaEliminacion(ResultadoEliminacion resultado, string registro)
        {
            switch (resultado)
            {
                case ResultadoEliminacion.NoEncontrado:
                    return NoEncontrado($"{registro} no existe.");
                case ResultadoEliminacion.Desactivado:
                    return Mensaje($"{registro} tiene registros relacionados, así que se DESACTIVÓ en lugar de eliminarse " +
                                   "(se conserva el historial).");
                default:
                    return Mensaje($"{registro} se eliminó correctamente.");
            }
        }
    }
}
