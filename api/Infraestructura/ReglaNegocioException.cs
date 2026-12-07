namespace EnviosExpress.API.Infraestructura
{
    /// <summary>
    /// Error "esperado" cuando se incumple una regla del negocio.
    /// El middleware lo convierte en una respuesta 400 (o el código indicado)
    /// con el mensaje que se escribió aquí.
    /// Ejemplo: throw new ReglaNegocioException("Agregue al menos un paquete.");
    /// </summary>
    public class ReglaNegocioException : Exception
    {
        public int CodigoHttp { get; }

        public ReglaNegocioException(string mensaje, int codigoHttp = StatusCodes.Status400BadRequest)
            : base(mensaje)
        {
            CodigoHttp = codigoHttp;
        }
    }
}
