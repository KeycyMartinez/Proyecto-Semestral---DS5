using System.Data;
using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    /// <summary>
    /// Consultas de los reportes. Cada método devuelve un ReporteDto genérico
    /// (columnas + filas) que luego se muestra en pantalla o se exporta a Excel/PDF.
    /// Las fechas "hasta" son EXCLUSIVAS: el controlador ya envía el día siguiente a las 00:00.
    /// </summary>
    public class ReportesRepository
    {
        private readonly Db db;

        public ReportesRepository(Db db)
        {
            this.db = db;
        }

        private static string TextoPeriodo(DateTime desde, DateTime hastaExclusivo)
        {
            return $"Período: {desde:dd/MM/yyyy} al {hastaExclusivo.AddDays(-1):dd/MM/yyyy}";
        }

        // ------------------------------------------------------------------
        // 1. Envíos realizados por período
        // ------------------------------------------------------------------
        public async Task<ReporteDto> EnviosPorPeriodoAsync(DateTime desde, DateTime hasta, string estado)
        {
            ReporteDto reporte = new ReporteDto
            {
                Titulo = "Envíos realizados por período",
                Descripcion = TextoPeriodo(desde, hasta) + (string.IsNullOrWhiteSpace(estado) ? "" : $" | Estado: {estado}"),
                Columnas = { "Guía", "Fecha", "Remitente", "Destinatario", "Destino", "Servicio", "Paquetes", "Peso (kg)", "Costo", "Estado" },
                Tipos = { "texto", "fecha", "texto", "texto", "texto", "texto", "entero", "decimal", "moneda", "texto" }
            };

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT Guia, FechaRegistro, Remitente, Destinatario, Provincia + ' - ' + ZonaDestino AS Destino, " +
                "Servicio, NumPaquetes, PesoTotalKg, CostoEnvio, EstadoActual " +
                "FROM vw_PanelEnvios " +
                "WHERE FechaRegistro >= @desde AND FechaRegistro < @hasta " +
                "AND (@estado IS NULL OR EstadoActual = @estado) " +
                "ORDER BY FechaRegistro", conexion);
            cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = desde;
            cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = hasta;
            cmd.Parameters.Add("@estado", SqlDbType.VarChar, 20).Value = Db.ValorONulo(Db.TextoONulo(estado));

            int cantidad = 0;
            decimal ingresos = 0;

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                string estadoFila = (string)lector["EstadoActual"];
                decimal costo = (decimal)lector["CostoEnvio"];

                reporte.Filas.Add(new List<object>
                {
                    (string)lector["Guia"],
                    (DateTime)lector["FechaRegistro"],
                    (string)lector["Remitente"],
                    (string)lector["Destinatario"],
                    (string)lector["Destino"],
                    (string)lector["Servicio"],
                    Convert.ToInt32(lector["NumPaquetes"]),
                    Convert.ToDecimal(lector["PesoTotalKg"]),
                    costo,
                    estadoFila
                });

                cantidad++;
                if (estadoFila != "Cancelado")
                {
                    ingresos += costo;
                }
            }

            reporte.Totales.Add($"Total de envíos: {cantidad}");
            reporte.Totales.Add($"Ingresos (sin cancelados): ${ingresos:N2}");
            return reporte;
        }

        // ------------------------------------------------------------------
        // 2. Envíos pendientes y entregados por estado
        // ------------------------------------------------------------------
        public async Task<ReporteDto> EnviosPorEstadoAsync(DateTime desde, DateTime hasta)
        {
            ReporteDto reporte = new ReporteDto
            {
                Titulo = "Envíos pendientes y entregados por estado",
                Descripcion = TextoPeriodo(desde, hasta),
                Columnas = { "Estado", "Situación", "Cantidad", "Porcentaje", "Monto" },
                Tipos = { "texto", "texto", "entero", "porcentaje", "moneda" }
            };

            List<(string Estado, int Cantidad, decimal Monto)> datos = new List<(string, int, decimal)>();

            using (SqlConnection conexion = await db.AbrirConexionAsync())
            using (SqlCommand cmd = new SqlCommand(
                "SELECT EstadoActual, COUNT(*) AS Cantidad, SUM(CostoEnvio) AS Monto " +
                "FROM Envios WHERE FechaRegistro >= @desde AND FechaRegistro < @hasta " +
                "GROUP BY EstadoActual ORDER BY COUNT(*) DESC", conexion))
            {
                cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = desde;
                cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = hasta;

                using SqlDataReader lector = await cmd.ExecuteReaderAsync();
                while (await lector.ReadAsync())
                {
                    datos.Add(((string)lector["EstadoActual"],
                               Convert.ToInt32(lector["Cantidad"]),
                               Convert.ToDecimal(lector["Monto"])));
                }
            }

            int total = datos.Sum(d => d.Cantidad);
            int pendientes = 0, entregados = 0, cerrados = 0;

            foreach (var fila in datos)
            {
                string situacion;
                if (fila.Estado == "Entregado") { situacion = "Entregado"; entregados += fila.Cantidad; }
                else if (fila.Estado == "Devuelto" || fila.Estado == "Cancelado") { situacion = "Cerrado"; cerrados += fila.Cantidad; }
                else { situacion = "Pendiente"; pendientes += fila.Cantidad; }

                decimal porcentaje = total == 0 ? 0 : Math.Round(fila.Cantidad * 100m / total, 2);
                reporte.Filas.Add(new List<object> { fila.Estado, situacion, fila.Cantidad, porcentaje, fila.Monto });
            }

            reporte.Totales.Add($"Total de envíos: {total}");
            reporte.Totales.Add($"Pendientes: {pendientes} | Entregados: {entregados} | Devueltos o cancelados: {cerrados}");
            return reporte;
        }

        // ------------------------------------------------------------------
        // 3. Envíos y paquetes por remitente (cliente)
        // ------------------------------------------------------------------
        public async Task<ReporteDto> EnviosPorClienteAsync(DateTime desde, DateTime hasta)
        {
            ReporteDto reporte = new ReporteDto
            {
                Titulo = "Envíos y paquetes por cliente (remitente)",
                Descripcion = TextoPeriodo(desde, hasta),
                Columnas = { "Cédula", "Cliente", "Envíos", "Paquetes", "Peso total (kg)", "Monto facturado" },
                Tipos = { "texto", "texto", "entero", "entero", "decimal", "moneda" }
            };

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT r.Cedula, r.Nombre + ' ' + r.Apellido AS Cliente, COUNT(e.IdEnvio) AS Envios, " +
                "ISNULL(SUM(p.NumPaquetes), 0) AS Paquetes, ISNULL(SUM(p.PesoTotal), 0) AS PesoKg, " +
                "ISNULL(SUM(CASE WHEN e.EstadoActual <> 'Cancelado' THEN e.CostoEnvio ELSE 0 END), 0) AS Monto " +
                "FROM Remitentes r " +
                "INNER JOIN Envios e ON e.IdRemitente = r.IdRemitente " +
                "    AND e.FechaRegistro >= @desde AND e.FechaRegistro < @hasta " +
                "LEFT JOIN (SELECT IdEnvio, COUNT(*) AS NumPaquetes, SUM(PesoKg) AS PesoTotal " +
                "           FROM Paquetes GROUP BY IdEnvio) p ON p.IdEnvio = e.IdEnvio " +
                "GROUP BY r.IdRemitente, r.Cedula, r.Nombre, r.Apellido " +
                "ORDER BY COUNT(e.IdEnvio) DESC, Monto DESC", conexion);
            cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = desde;
            cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = hasta;

            int clientes = 0;
            decimal montoTotal = 0;

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                decimal monto = Convert.ToDecimal(lector["Monto"]);
                reporte.Filas.Add(new List<object>
                {
                    (string)lector["Cedula"],
                    (string)lector["Cliente"],
                    Convert.ToInt32(lector["Envios"]),
                    Convert.ToInt32(lector["Paquetes"]),
                    Convert.ToDecimal(lector["PesoKg"]),
                    monto
                });
                clientes++;
                montoTotal += monto;
            }

            reporte.Totales.Add($"Clientes con envíos: {clientes}");
            reporte.Totales.Add($"Monto total (sin cancelados): ${montoTotal:N2}");
            return reporte;
        }

        // ------------------------------------------------------------------
        // 4. Ingresos por sucursal de origen
        //    (misma idea que vw_IngresosPorSucursal, pero con filtro de fechas en el ON
        //     para que las sucursales sin envíos aparezcan con 0)
        // ------------------------------------------------------------------
        public async Task<ReporteDto> IngresosPorSucursalAsync(DateTime desde, DateTime hasta)
        {
            ReporteDto reporte = new ReporteDto
            {
                Titulo = "Ingresos por sucursal",
                Descripcion = TextoPeriodo(desde, hasta) + " | Excluye envíos cancelados",
                Columnas = { "Sucursal", "Envíos", "Ingresos", "Promedio por envío", "Contra entrega cobrada" },
                Tipos = { "texto", "entero", "moneda", "moneda", "moneda" }
            };

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT s.Nombre AS Sucursal, COUNT(e.IdEnvio) AS Envios, " +
                "ISNULL(SUM(e.CostoEnvio), 0) AS Ingresos, ISNULL(SUM(e.MontoContraEntrega), 0) AS ContraEntrega " +
                "FROM Sucursales s " +
                "LEFT JOIN Envios e ON e.IdSucursalOrigen = s.IdSucursal " +
                "    AND e.EstadoActual <> 'Cancelado' " +
                "    AND e.FechaRegistro >= @desde AND e.FechaRegistro < @hasta " +
                "GROUP BY s.IdSucursal, s.Nombre " +
                "ORDER BY Ingresos DESC, s.Nombre", conexion);
            cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = desde;
            cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = hasta;

            int totalEnvios = 0;
            decimal totalIngresos = 0;

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                int envios = Convert.ToInt32(lector["Envios"]);
                decimal ingresos = Convert.ToDecimal(lector["Ingresos"]);
                decimal promedio = envios == 0 ? 0 : Math.Round(ingresos / envios, 2);

                reporte.Filas.Add(new List<object>
                {
                    (string)lector["Sucursal"], envios, ingresos, promedio, Convert.ToDecimal(lector["ContraEntrega"])
                });
                totalEnvios += envios;
                totalIngresos += ingresos;
            }

            reporte.Totales.Add($"Total de envíos: {totalEnvios}");
            reporte.Totales.Add($"Ingresos totales: ${totalIngresos:N2}");
            return reporte;
        }

        // ------------------------------------------------------------------
        // 5. Envíos por zona de destino
        // ------------------------------------------------------------------
        public async Task<ReporteDto> EnviosPorZonaAsync(DateTime desde, DateTime hasta)
        {
            ReporteDto reporte = new ReporteDto
            {
                Titulo = "Envíos por zona de destino",
                Descripcion = TextoPeriodo(desde, hasta),
                Columnas = { "Provincia", "Zona", "Envíos", "Entregados", "Pendientes", "Monto" },
                Tipos = { "texto", "texto", "entero", "entero", "entero", "moneda" }
            };

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT z.Provincia, z.Nombre AS Zona, COUNT(e.IdEnvio) AS Envios, " +
                "SUM(CASE WHEN e.EstadoActual = 'Entregado' THEN 1 ELSE 0 END) AS Entregados, " +
                "SUM(CASE WHEN e.EstadoActual IN ('Registrado','En tránsito','En sucursal destino','En reparto','Intento fallido') " +
                "    THEN 1 ELSE 0 END) AS Pendientes, " +
                "ISNULL(SUM(CASE WHEN e.EstadoActual <> 'Cancelado' THEN e.CostoEnvio ELSE 0 END), 0) AS Monto " +
                "FROM Zonas z " +
                "LEFT JOIN Destinatarios d ON d.IdZona = z.IdZona " +
                "LEFT JOIN Envios e ON e.IdDestinatario = d.IdDestinatario " +
                "    AND e.FechaRegistro >= @desde AND e.FechaRegistro < @hasta " +
                "GROUP BY z.IdZona, z.Provincia, z.Nombre " +
                "ORDER BY COUNT(e.IdEnvio) DESC, z.Provincia, z.Nombre", conexion);
            cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = desde;
            cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = hasta;

            int totalEnvios = 0;
            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                int envios = Convert.ToInt32(lector["Envios"]);
                reporte.Filas.Add(new List<object>
                {
                    (string)lector["Provincia"],
                    (string)lector["Zona"],
                    envios,
                    Convert.ToInt32(lector["Entregados"]),
                    Convert.ToInt32(lector["Pendientes"]),
                    Convert.ToDecimal(lector["Monto"])
                });
                totalEnvios += envios;
            }

            reporte.Totales.Add($"Total de envíos: {totalEnvios}");
            return reporte;
        }

        // ------------------------------------------------------------------
        // 6. (Extra) Efectivo contra entrega por liquidar — vista vw_EfectivoPorLiquidar
        // ------------------------------------------------------------------
        public async Task<ReporteDto> EfectivoPorLiquidarAsync()
        {
            ReporteDto reporte = new ReporteDto
            {
                Titulo = "Efectivo contra entrega por liquidar",
                Descripcion = "Entregas cobradas que cada repartidor aún debe entregar a la empresa",
                Columnas = { "Repartidor", "Entregas pendientes", "Efectivo por liquidar" },
                Tipos = { "texto", "entero", "moneda" }
            };

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT Repartidor, EntregasPendientes, EfectivoPorLiquidar FROM vw_EfectivoPorLiquidar " +
                "ORDER BY EfectivoPorLiquidar DESC", conexion);

            decimal total = 0;
            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                decimal monto = Convert.ToDecimal(lector["EfectivoPorLiquidar"]);
                reporte.Filas.Add(new List<object>
                {
                    (string)lector["Repartidor"], Convert.ToInt32(lector["EntregasPendientes"]), monto
                });
                total += monto;
            }

            reporte.Totales.Add($"Total por liquidar: ${total:N2}");
            return reporte;
        }

        // ------------------------------------------------------------------
        // Resumen para el panel principal del sitio web
        // ------------------------------------------------------------------
        public async Task<DashboardDto> ObtenerResumenAsync()
        {
            DashboardDto resumen = new DashboardDto();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT " +
                " (SELECT COUNT(*) FROM Envios WHERE CAST(FechaRegistro AS DATE) = CAST(GETDATE() AS DATE)) AS EnviosHoy, " +
                " (SELECT COUNT(*) FROM Envios WHERE EstadoActual IN " +
                "     ('Registrado','En tránsito','En sucursal destino','En reparto','Intento fallido')) AS Pendientes, " +
                " (SELECT COUNT(*) FROM Envios WHERE EstadoActual = 'Entregado' " +
                "     AND CAST(FechaEntrega AS DATE) = CAST(GETDATE() AS DATE)) AS EntregadosHoy, " +
                " (SELECT COUNT(*) FROM Envios WHERE EstadoActual = 'Intento fallido') AS IntentosFallidos, " +
                " (SELECT ISNULL(SUM(CostoEnvio), 0) FROM Envios WHERE EstadoActual <> 'Cancelado' " +
                "     AND FechaRegistro >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)) AS IngresosMes, " +
                " (SELECT ISNULL(SUM(EfectivoPorLiquidar), 0) FROM vw_EfectivoPorLiquidar) AS EfectivoPorLiquidar; " +
                "SELECT EstadoActual, COUNT(*) AS Cantidad FROM Envios GROUP BY EstadoActual ORDER BY COUNT(*) DESC;",
                conexion);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            if (await lector.ReadAsync())
            {
                resumen.EnviosHoy = Convert.ToInt32(lector["EnviosHoy"]);
                resumen.Pendientes = Convert.ToInt32(lector["Pendientes"]);
                resumen.EntregadosHoy = Convert.ToInt32(lector["EntregadosHoy"]);
                resumen.IntentosFallidos = Convert.ToInt32(lector["IntentosFallidos"]);
                resumen.IngresosMes = Convert.ToDecimal(lector["IngresosMes"]);
                resumen.EfectivoPorLiquidar = Convert.ToDecimal(lector["EfectivoPorLiquidar"]);
            }

            // Segundo resultado: cantidad de envíos por estado
            if (await lector.NextResultAsync())
            {
                while (await lector.ReadAsync())
                {
                    resumen.PorEstado.Add(new ConteoDto
                    {
                        Nombre = (string)lector["EstadoActual"],
                        Cantidad = Convert.ToInt32(lector["Cantidad"])
                    });
                }
            }

            return resumen;
        }
    }
}
