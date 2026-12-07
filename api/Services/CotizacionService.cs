using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Repositories;
using Microsoft.Extensions.Options;

namespace EnviosExpress.API.Services
{
    /// <summary>
    /// FUNCIONALIDAD ESPECIAL: Cotización inteligente.
    ///
    /// Precio = TarifaBaseZonaDestino + (PesoKg × PrecioPorKgServicio) + (DistanciaKm × TarifaPorKm)
    ///
    /// - Los dos primeros términos son la fórmula del Proyecto #1 (reproduce los 10 envíos de prueba).
    /// - El término por km usa la distancia de Google Maps y la TarifaPorKm de appsettings.json.
    ///   Con TarifaPorKm = 0 el precio queda EXACTAMENTE igual al del Proyecto #1.
    /// - La fecha estimada la calcula TiempoEntregaService con las políticas de la empresa.
    ///
    /// La misma clase se usa al cotizar y al registrar un envío, para que nunca den precios distintos.
    /// </summary>
    public class CotizacionService
    {
        private readonly SucursalesRepository sucursales;
        private readonly ZonasRepository zonas;
        private readonly ServiciosRepository servicios;
        private readonly GoogleMapsService google;
        private readonly TiempoEntregaService tiempoEntrega;
        private readonly PoliticasEnvio politicas;

        public CotizacionService(SucursalesRepository sucursales, ZonasRepository zonas, ServiciosRepository servicios,
                                 GoogleMapsService google, TiempoEntregaService tiempoEntrega,
                                 IOptions<PoliticasEnvio> opciones)
        {
            this.sucursales = sucursales;
            this.zonas = zonas;
            this.servicios = servicios;
            this.google = google;
            this.tiempoEntrega = tiempoEntrega;
            politicas = opciones.Value;
        }

        public async Task<CotizacionResultadoDto> CalcularAsync(int idSucursalOrigen, int idZonaDestino,
            string direccionDestino, int idServicio, decimal pesoKg, DateTime fechaRecepcion, bool consultarRuta)
        {
            // ---- 1. Validar datos de entrada ----
            if (pesoKg <= 0)
            {
                throw new ReglaNegocioException("El peso total debe ser mayor que cero.");
            }

            SucursalDto origen = await sucursales.ObtenerAsync(idSucursalOrigen);
            if (origen == null || !origen.Activa)
            {
                throw new ReglaNegocioException("La sucursal de origen no existe o está inactiva.");
            }

            ZonaDto zona = await zonas.ObtenerAsync(idZonaDestino);
            if (zona == null || !zona.Activa)
            {
                throw new ReglaNegocioException("La zona de destino no existe o está inactiva.");
            }

            ServicioDto servicio = await servicios.ObtenerAsync(idServicio);
            if (servicio == null || !servicio.Activo)
            {
                throw new ReglaNegocioException("El tipo de servicio no existe o está inactivo.");
            }

            // ---- 2. Cobertura: regla que ya existía en frmEnvios ----
            bool esMismoDia = servicio.DiasEstimados == 0;
            if (esMismoDia && !string.Equals(origen.Provincia, zona.Provincia, StringComparison.OrdinalIgnoreCase))
            {
                throw new ReglaNegocioException(
                    $"El servicio {servicio.Nombre} solo está disponible dentro de la misma provincia " +
                    $"(origen: {origen.Provincia}, destino: {zona.Provincia}). Elija otro servicio.");
            }

            // ---- 3. Distancia y duración con Google Maps ----
            string textoOrigen = $"{origen.Direccion}, {origen.Zona}, {origen.Provincia}, Panamá";
            string textoDestino = string.IsNullOrWhiteSpace(direccionDestino)
                ? $"{zona.Nombre}, {zona.Provincia}, Panamá"
                : $"{direccionDestino.Trim()}, {zona.Nombre}, {zona.Provincia}, Panamá";

            RutaGoogle ruta = consultarRuta ? await google.CalcularRutaAsync(textoOrigen, textoDestino) : null;

            // ---- 4. Precio ----
            decimal costoBase = zona.TarifaBase;
            decimal costoPeso = pesoKg * servicio.PrecioPorKg;
            decimal costoDistancia = ruta != null ? ruta.DistanciaKm * politicas.TarifaPorKm : 0m;
            // Se redondea el total (igual que frmEnvios del Proyecto #1)
            decimal costoTotal = Math.Round(costoBase + costoPeso + costoDistancia, 2);

            // ---- 5. Fecha estimada con las políticas de la empresa ----
            ResultadoTiempoEntrega tiempo = tiempoEntrega.Calcular(
                fechaRecepcion, servicio.Nombre, servicio.DiasEstimados, ruta?.DuracionMinutos);

            if (!tiempo.Disponible)
            {
                throw new ReglaNegocioException(tiempo.MotivoNoDisponible);
            }

            // ---- 6. Armar la respuesta con su explicación ----
            CotizacionResultadoDto resultado = new CotizacionResultadoDto
            {
                IdSucursalOrigen = origen.IdSucursal,
                IdZonaDestino = zona.IdZona,
                IdServicio = servicio.IdServicio,
                DireccionDestino = direccionDestino,
                SucursalOrigen = origen.Nombre,
                ZonaDestino = $"{zona.Provincia} - {zona.Nombre}",
                Servicio = servicio.Nombre,
                PesoKg = pesoKg,
                DistanciaKm = ruta?.DistanciaKm,
                DuracionMinutos = ruta?.DuracionMinutos,
                FuenteDistancia = ruta != null
                    ? "Google Maps Routes API"
                    : (google.EstaConfigurado ? "Google no devolvió ruta" : "Google Maps no configurado"),
                TarifaBase = zona.TarifaBase,
                PrecioPorKg = servicio.PrecioPorKg,
                TarifaPorKm = politicas.TarifaPorKm,
                CostoBase = Math.Round(costoBase, 2),
                CostoPeso = Math.Round(costoPeso, 2),
                CostoDistancia = Math.Round(costoDistancia, 2),
                CostoTotal = costoTotal,
                FechaRecepcion = fechaRecepcion,
                FechaEstimada = tiempo.FechaEstimada,
                UrlRuta = GoogleMapsService.UrlParaVerRuta(textoOrigen, textoDestino)
            };

            resultado.Explicacion.Add($"Tarifa base de la zona {resultado.ZonaDestino}: ${costoBase:N2}.");
            resultado.Explicacion.Add($"Peso: {pesoKg:N2} kg × ${servicio.PrecioPorKg:N2}/kg ({servicio.Nombre}) = ${costoPeso:N2}.");

            if (ruta != null)
            {
                resultado.Explicacion.Add(
                    $"Ruta según Google: {ruta.DistanciaKm:N2} km, aprox. {ruta.DuracionMinutos} min de conducción.");
                resultado.Explicacion.Add(
                    $"Distancia: {ruta.DistanciaKm:N2} km × ${politicas.TarifaPorKm:N2}/km = ${costoDistancia:N2}.");
            }
            else if (consultarRuta)
            {
                resultado.Explicacion.Add("Sin datos de ruta (" + resultado.FuenteDistancia + "): no se cobra componente por km.");
            }

            resultado.Explicacion.AddRange(tiempo.Explicacion);
            return resultado;
        }
    }
}
