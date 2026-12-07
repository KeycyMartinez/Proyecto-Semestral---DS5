using System.Globalization;

namespace EnviosExpress.API.Infraestructura
{
    /// <summary>
    /// Reglas de la empresa que se leen de la sección "Politicas" de appsettings.json.
    /// Ninguno de estos valores está fijo en el código: el equipo/profesor los confirma
    /// y se cambian en appsettings.json sin recompilar.
    /// </summary>
    public class PoliticasEnvio
    {
        /// <summary>Hora en que empieza el procesamiento de paquetes (formato HH:mm).</summary>
        public string HoraApertura { get; set; } = "08:00";

        /// <summary>Paquetes recibidos después de esta hora se procesan el siguiente día hábil.</summary>
        public string HoraCierre { get; set; } = "17:00";

        /// <summary>El servicio "Mismo día" solo se acepta antes de esta hora.</summary>
        public string HoraCorteMismoDia { get; set; } = "12:00";

        /// <summary>Días en que se trabaja: 0 = domingo, 1 = lunes ... 6 = sábado.</summary>
        public List<int> DiasLaborables { get; set; } = new List<int>();

        /// <summary>Feriados en formato yyyy-MM-dd.</summary>
        public List<string> Feriados { get; set; } = new List<string>();

        /// <summary>Precio por kilómetro de ruta. 0 = el costo queda igual que en el Proyecto #1.</summary>
        public decimal TarifaPorKm { get; set; } = 0m;

        /// <summary>Si la ruta de Google dura más que esto, no se ofrece "Mismo día".</summary>
        public int MinutosRutaMaxMismoDia { get; set; } = 120;

        /// <summary>Cada bloque de estos minutos de conducción suma un día hábil extra.</summary>
        public int MinutosRutaPorDiaExtra { get; set; } = 480;

        /// <summary>Un envío "Registrado" sin moverse por más de estas horas genera una alerta.</summary>
        public int HorasAlertaSinDespacho { get; set; } = 24;

        // ----- Métodos de ayuda (convierten el texto de appsettings a tipos de C#) -----

        public TimeSpan Apertura() => ConvertirHora(HoraApertura, new TimeSpan(8, 0, 0));
        public TimeSpan Cierre() => ConvertirHora(HoraCierre, new TimeSpan(17, 0, 0));
        public TimeSpan CorteMismoDia() => ConvertirHora(HoraCorteMismoDia, new TimeSpan(12, 0, 0));

        public bool EsDiaHabil(DateTime fecha)
        {
            // Si no se configuraron días, se asume lunes a sábado
            List<int> dias = DiasLaborables.Count > 0 ? DiasLaborables : new List<int> { 1, 2, 3, 4, 5, 6 };

            if (!dias.Contains((int)fecha.DayOfWeek))
            {
                return false;
            }

            string texto = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return !Feriados.Contains(texto);
        }

        private static TimeSpan ConvertirHora(string texto, TimeSpan porDefecto)
        {
            return TimeSpan.TryParseExact(texto, @"hh\:mm", CultureInfo.InvariantCulture, out TimeSpan hora)
                ? hora
                : porDefecto;
        }
    }
}
