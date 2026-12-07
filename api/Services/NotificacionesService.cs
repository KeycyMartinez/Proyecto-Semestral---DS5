using EnviosExpress.API.Dtos;
using EnviosExpress.API.Infraestructura;
using EnviosExpress.API.Repositories;
using Microsoft.Extensions.Options;

namespace EnviosExpress.API.Services
{
    /// <summary>
    /// Genera alertas AUTOMÁTICAS revisando el estado de los envíos en el momento de la consulta.
    /// No necesita tabla nueva: las alertas se calculan con los datos que ya existen.
    /// Windows Forms y el sitio web consultan cada 60 segundos y muestran el aviso.
    ///
    /// Condiciones:
    ///  - Atrasado: pasó la fecha estimada y el envío no ha terminado.
    ///  - Intento fallido: hay que reprogramar la entrega o devolver.
    ///  - Pendiente de despacho: sigue "Registrado" después de X horas.
    ///  - Entregado: se entregó en las últimas 24 horas.
    ///  - Efectivo por liquidar (solo Admin): repartidores con contra entrega sin entregar.
    /// </summary>
    public class NotificacionesService
    {
        private readonly EnviosRepository envios;
        private readonly TiempoEntregaService tiempoEntrega;
        private readonly PoliticasEnvio politicas;

        public NotificacionesService(EnviosRepository envios, TiempoEntregaService tiempoEntrega,
                                     IOptions<PoliticasEnvio> opciones)
        {
            this.envios = envios;
            this.tiempoEntrega = tiempoEntrega;
            politicas = opciones.Value;
        }

        public async Task<List<NotificacionDto>> GenerarAsync(bool esAdmin)
        {
            List<NotificacionDto> alertas = new List<NotificacionDto>();
            DateTime ahora = DateTime.Now;

            foreach (EnvioAlertaDto envio in await envios.ListarParaAlertasAsync())
            {
                if (envio.EstadoActual == EstadosEnvio.Entregado)
                {
                    alertas.Add(Crear("Entregado", "exito", "Envío entregado",
                        $"{envio.Guia} fue entregado a {envio.Destinatario}.", envio, envio.FechaEntrega ?? ahora));
                    continue;
                }

                if (envio.EstadoActual == EstadosEnvio.IntentoFallido)
                {
                    alertas.Add(Crear("IntentoFallido", "peligro", "Intento de entrega fallido",
                        $"{envio.Guia} ({envio.Destinatario}) necesita reprogramar la entrega o registrar la devolución.",
                        envio, envio.FechaRegistro));
                }

                double horasSinMover = (ahora - envio.FechaRegistro).TotalHours;
                if (envio.EstadoActual == EstadosEnvio.Registrado && horasSinMover >= politicas.HorasAlertaSinDespacho)
                {
                    alertas.Add(Crear("PendienteDespacho", "advertencia", "Pendiente de despacho",
                        $"{envio.Guia} lleva {(int)horasSinMover} horas registrado sin salir de la sucursal.",
                        envio, envio.FechaRegistro));
                }

                DateTime estimada = tiempoEntrega.FechaEstimadaDeEnvio(envio.FechaRegistro, envio.Servicio, envio.DiasEstimados);
                if (ahora > estimada)
                {
                    alertas.Add(Crear("Atrasado", "peligro", "Envío atrasado",
                        $"{envio.Guia} debía entregarse el {estimada:dd/MM/yyyy HH:mm} ({envio.Servicio}). " +
                        $"Estado actual: {envio.EstadoActual}.", envio, estimada));
                }
            }

            if (esAdmin)
            {
                foreach (EfectivoPendienteDto pendiente in await envios.ListarEfectivoPorLiquidarAsync())
                {
                    alertas.Add(new NotificacionDto
                    {
                        Tipo = "EfectivoPorLiquidar",
                        Nivel = "advertencia",
                        Titulo = "Efectivo por liquidar",
                        Mensaje = $"{pendiente.Repartidor} debe liquidar ${pendiente.EfectivoPorLiquidar:N2} " +
                                  $"de {pendiente.EntregasPendientes} entrega(s) contra entrega.",
                        Fecha = ahora
                    });
                }
            }

            // Primero lo más urgente, luego lo más reciente
            return alertas
                .OrderBy(a => Prioridad(a.Nivel))
                .ThenByDescending(a => a.Fecha)
                .ToList();
        }

        private static NotificacionDto Crear(string tipo, string nivel, string titulo, string mensaje,
                                             EnvioAlertaDto envio, DateTime fecha)
        {
            return new NotificacionDto
            {
                Tipo = tipo,
                Nivel = nivel,
                Titulo = titulo,
                Mensaje = mensaje,
                Guia = envio.Guia,
                IdEnvio = envio.IdEnvio,
                Fecha = fecha
            };
        }

        private static int Prioridad(string nivel)
        {
            switch (nivel)
            {
                case "peligro": return 0;
                case "advertencia": return 1;
                case "info": return 2;
                default: return 3;
            }
        }
    }
}
