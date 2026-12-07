using System.Globalization;
using EnviosExpress.API.Infraestructura;
using Microsoft.Extensions.Options;

namespace EnviosExpress.API.Services
{
    public class ResultadoTiempoEntrega
    {
        public DateTime FechaEstimada { get; set; }
        public bool Disponible { get; set; } = true;
        public string MotivoNoDisponible { get; set; }
        public List<string> Explicacion { get; set; } = new List<string>();
    }

    /// <summary>
    /// Calcula la FECHA ESTIMADA DE ENTREGA con las reglas de la empresa.
    /// Google Maps solo aporta la duración del recorrido; la fecha la decide esta clase:
    ///  1. Si se recibe en día no laborable, feriado o después del cierre, empieza el siguiente día hábil.
    ///  2. Se suman los "DiasEstimados" del servicio en días hábiles.
    ///  3. Rutas muy largas suman días extra.
    ///  4. "Mismo día" solo antes de la hora de corte y si la ruta no es demasiado larga.
    /// </summary>
    public class TiempoEntregaService
    {
        private readonly PoliticasEnvio politicas;
        private static readonly CultureInfo Espanol = new CultureInfo("es-PA");

        public TiempoEntregaService(IOptions<PoliticasEnvio> opciones)
        {
            politicas = opciones.Value;
        }

        public ResultadoTiempoEntrega Calcular(DateTime recepcion, string nombreServicio, int diasEstimados, int? minutosRuta)
        {
            ResultadoTiempoEntrega resultado = new ResultadoTiempoEntrega();
            TimeSpan apertura = politicas.Apertura();
            TimeSpan cierre = politicas.Cierre();
            TimeSpan corte = politicas.CorteMismoDia();

            resultado.Explicacion.Add($"Recepción: {recepcion.ToString("dddd dd/MM/yyyy HH:mm", Espanol)}.");

            // ---- 1. ¿Cuándo empieza realmente el procesamiento? ----
            DateTime inicio = recepcion;
            if (!politicas.EsDiaHabil(recepcion.Date))
            {
                inicio = SiguienteDiaHabil(recepcion.Date) + apertura;
                resultado.Explicacion.Add(
                    $"Se recibió en un día no laborable o feriado: el proceso inicia el {inicio.ToString("dddd dd/MM", Espanol)}.");
            }
            else if (recepcion.TimeOfDay > cierre)
            {
                inicio = SiguienteDiaHabil(recepcion.Date) + apertura;
                resultado.Explicacion.Add(
                    $"Se recibió después del cierre ({FormatoHora(cierre)}): el proceso inicia el {inicio.ToString("dddd dd/MM", Espanol)}.");
            }
            else if (recepcion.TimeOfDay < apertura)
            {
                inicio = recepcion.Date + apertura;
                resultado.Explicacion.Add($"Se recibió antes de la apertura: el proceso inicia a las {FormatoHora(apertura)}.");
            }

            // ---- 2a. Servicio "Mismo día" (DiasEstimados = 0) ----
            if (diasEstimados == 0)
            {
                resultado.FechaEstimada = inicio.Date + cierre;

                bool mismoDiaHabil = inicio.Date == recepcion.Date;
                if (!mismoDiaHabil || recepcion.TimeOfDay > corte)
                {
                    resultado.Disponible = false;
                    resultado.MotivoNoDisponible =
                        $"El servicio {nombreServicio} solo se acepta en días hábiles antes de las {FormatoHora(corte)}. " +
                        "Elija otro servicio (por ejemplo, Express).";
                    resultado.Explicacion.Add(resultado.MotivoNoDisponible);
                    return resultado;
                }

                if (minutosRuta.HasValue && minutosRuta.Value > politicas.MinutosRutaMaxMismoDia)
                {
                    resultado.Disponible = false;
                    resultado.MotivoNoDisponible =
                        $"La ruta estimada ({minutosRuta} min) supera el máximo de {politicas.MinutosRutaMaxMismoDia} min " +
                        $"permitido para {nombreServicio}. Elija otro servicio.";
                    resultado.Explicacion.Add(resultado.MotivoNoDisponible);
                    return resultado;
                }

                resultado.Explicacion.Add($"Servicio {nombreServicio}: entrega hoy antes de las {FormatoHora(cierre)}.");
                return resultado;
            }

            // ---- 2b. Servicios con días (Estándar, Express...) ----
            int dias = diasEstimados;
            resultado.Explicacion.Add($"El servicio {nombreServicio} toma {dias} día(s) hábil(es).");

            // ---- 3. Rutas largas suman días ----
            if (minutosRuta.HasValue && politicas.MinutosRutaPorDiaExtra > 0)
            {
                int diasExtra = minutosRuta.Value / politicas.MinutosRutaPorDiaExtra;
                if (diasExtra > 0)
                {
                    dias += diasExtra;
                    resultado.Explicacion.Add(
                        $"La ruta dura {minutosRuta} min: se suma(n) {diasExtra} día(s) hábil(es) por traslado.");
                }
            }

            DateTime fecha = inicio.Date;
            for (int i = 0; i < dias; i++)
            {
                fecha = SiguienteDiaHabil(fecha);
            }

            resultado.FechaEstimada = fecha + cierre;
            resultado.Explicacion.Add("No se cuentan domingos ni feriados configurados.");
            resultado.Explicacion.Add(
                $"Entrega estimada: {fecha.ToString("dddd dd/MM/yyyy", Espanol)} antes de las {FormatoHora(cierre)}.");
            return resultado;
        }

        /// <summary>Fecha estimada de un envío ya registrado (sin datos de ruta).</summary>
        public DateTime FechaEstimadaDeEnvio(DateTime fechaRegistro, string servicio, int diasEstimados)
        {
            return Calcular(fechaRegistro, servicio, diasEstimados, null).FechaEstimada;
        }

        private DateTime SiguienteDiaHabil(DateTime fecha)
        {
            DateTime siguiente = fecha.Date.AddDays(1);
            int intentos = 0;
            while (!politicas.EsDiaHabil(siguiente) && intentos < 30)
            {
                siguiente = siguiente.AddDays(1);
                intentos++;
            }
            return siguiente;
        }

        private static string FormatoHora(TimeSpan hora)
        {
            return hora.ToString(@"hh\:mm");
        }
    }
}
