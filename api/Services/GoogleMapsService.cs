using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace EnviosExpress.API.Services
{
    public class RutaGoogle
    {
        public decimal DistanciaKm { get; set; }
        public int DuracionMinutos { get; set; }
    }

    /// <summary>
    /// Llama a Google Maps Routes API (computeRoutes) desde el BACKEND.
    /// La clave nunca viaja a Windows Forms ni al navegador.
    /// Google devuelve distancia y duración de CONDUCCIÓN; la fecha de entrega
    /// la calcula TiempoEntregaService con las reglas de la empresa.
    ///
    /// Si no hay clave configurada o Google falla, devuelve null y la cotización
    /// sigue funcionando sin el componente por kilómetro.
    /// </summary>
    public class GoogleMapsService
    {
        private const string UrlRoutes = "https://routes.googleapis.com/directions/v2:computeRoutes";

        private readonly HttpClient http;
        private readonly string apiKey;
        private readonly ILogger<GoogleMapsService> logger;

        public GoogleMapsService(HttpClient http, IConfiguration configuracion, ILogger<GoogleMapsService> logger)
        {
            this.http = http;
            this.logger = logger;
            apiKey = configuracion["GoogleMaps:ApiKey"];
        }

        public bool EstaConfigurado => !string.IsNullOrWhiteSpace(apiKey);

        public async Task<RutaGoogle> CalcularRutaAsync(string origen, string destino)
        {
            if (!EstaConfigurado)
            {
                return null;
            }

            // Cuerpo de la petición según la documentación de Routes API
            var cuerpo = new
            {
                origin = new { address = origen },
                destination = new { address = destino },
                travelMode = "DRIVE",
                languageCode = "es",
                regionCode = "PA",
                units = "METRIC"
            };

            using HttpRequestMessage solicitud = new HttpRequestMessage(HttpMethod.Post, UrlRoutes);
            solicitud.Headers.Add("X-Goog-Api-Key", apiKey);
            // FieldMask: pedimos SOLO los campos que usamos (Google lo exige y cobra según los campos)
            solicitud.Headers.Add("X-Goog-FieldMask", "routes.distanceMeters,routes.duration");
            solicitud.Content = JsonContent.Create(cuerpo);

            try
            {
                using HttpResponseMessage respuesta = await http.SendAsync(solicitud);
                string json = await respuesta.Content.ReadAsStringAsync();

                if (!respuesta.IsSuccessStatusCode)
                {
                    logger.LogWarning("Google Routes respondió {Codigo}: {Cuerpo}", (int)respuesta.StatusCode, json);
                    return null;
                }

                using JsonDocument documento = JsonDocument.Parse(json);
                if (!documento.RootElement.TryGetProperty("routes", out JsonElement rutas) || rutas.GetArrayLength() == 0)
                {
                    logger.LogWarning("Google Routes no encontró ruta entre '{Origen}' y '{Destino}'", origen, destino);
                    return null;
                }

                JsonElement ruta = rutas[0];
                int metros = ruta.TryGetProperty("distanceMeters", out JsonElement distancia) ? distancia.GetInt32() : 0;

                // La duración llega como texto, por ejemplo "1534s"
                string duracionTexto = ruta.TryGetProperty("duration", out JsonElement duracion) ? duracion.GetString() : "0s";
                double segundos = double.Parse(duracionTexto.TrimEnd('s'), CultureInfo.InvariantCulture);

                return new RutaGoogle
                {
                    DistanciaKm = Math.Round(metros / 1000m, 2),
                    DuracionMinutos = (int)Math.Ceiling(segundos / 60.0)
                };
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "No se pudo consultar Google Routes API");
                return null;
            }
        }

        /// <summary>Enlace público de Google Maps para ver la ruta (no usa la clave).</summary>
        public static string UrlParaVerRuta(string origen, string destino)
        {
            return "https://www.google.com/maps/dir/?api=1&travelmode=driving" +
                   "&origin=" + Uri.EscapeDataString(origen) +
                   "&destination=" + Uri.EscapeDataString(destino);
        }
    }
}
