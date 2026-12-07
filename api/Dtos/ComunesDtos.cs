namespace EnviosExpress.API.Dtos
{
    // DTO = Data Transfer Object: la "forma" del JSON que entra y sale de la API.

    /// <summary>Respuesta simple con un mensaje. Se usa para errores y confirmaciones.</summary>
    public class MensajeDto
    {
        public string Mensaje { get; set; }

        public MensajeDto() { }

        public MensajeDto(string mensaje)
        {
            Mensaje = mensaje;
        }
    }

    /// <summary>Respuesta al crear un registro: el id nuevo y un mensaje.</summary>
    public class CreadoDto
    {
        public int Id { get; set; }
        public string Mensaje { get; set; }
    }

    /// <summary>Par nombre/cantidad para gráficos y resúmenes.</summary>
    public class ConteoDto
    {
        public string Nombre { get; set; }
        public int Cantidad { get; set; }
    }
}
