using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Infraestructura
{
    /// <summary>
    /// Atrapa cualquier error que ocurra en un controlador y lo convierte en una
    /// respuesta JSON clara: { "Mensaje": "..." }.
    /// Así los controladores no necesitan try/catch en cada método y
    /// Windows Forms y el sitio web siempre reciben el mismo formato de error.
    /// </summary>
    public class ManejoErroresMiddleware
    {
        private readonly RequestDelegate siguiente;
        private readonly ILogger<ManejoErroresMiddleware> logger;
        private readonly IHostEnvironment entorno;

        public ManejoErroresMiddleware(RequestDelegate siguiente,
                                       ILogger<ManejoErroresMiddleware> logger,
                                       IHostEnvironment entorno)
        {
            this.siguiente = siguiente;
            this.logger = logger;
            this.entorno = entorno;
        }

        public async Task InvokeAsync(HttpContext contexto)
        {
            try
            {
                await siguiente(contexto);
            }
            catch (ReglaNegocioException ex)
            {
                // Regla del negocio incumplida (ej.: "Mismo día solo dentro de la misma provincia")
                await Responder(contexto, ex.CodigoHttp, ex.Message);
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                // Violación de UNIQUE (cédula, nombre de usuario, nombre de sucursal...)
                await Responder(contexto, StatusCodes.Status409Conflict,
                    "Ya existe un registro con ese valor (por ejemplo, la misma cédula, usuario o nombre).");
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                // 547 se usa tanto para llaves foráneas como para restricciones CHECK
                string mensaje = ex.Message.Contains("CHECK")
                    ? "El dato no cumple una regla de la base de datos (valor negativo, estado no permitido, etc.)."
                    : "La operación no es posible porque el registro está relacionado con otros datos.";
                await Responder(contexto, StatusCodes.Status409Conflict, mensaje);
            }
            catch (SqlException ex)
            {
                logger.LogError(ex, "Error de SQL Server");
                string mensaje = entorno.IsDevelopment()
                    ? "Error de base de datos: " + ex.Message
                    : "Ocurrió un error en la base de datos.";
                await Responder(contexto, StatusCodes.Status500InternalServerError, mensaje);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error no controlado");
                string mensaje = entorno.IsDevelopment()
                    ? "Error interno: " + ex.Message
                    : "Ocurrió un error interno. Intente de nuevo.";
                await Responder(contexto, StatusCodes.Status500InternalServerError, mensaje);
            }
        }

        private static async Task Responder(HttpContext contexto, int codigo, string mensaje)
        {
            if (contexto.Response.HasStarted)
            {
                return;   // ya se envió parte de la respuesta; no se puede cambiar
            }

            contexto.Response.Clear();
            contexto.Response.StatusCode = codigo;
            await contexto.Response.WriteAsJsonAsync(new MensajeDto(mensaje));
        }
    }
}
