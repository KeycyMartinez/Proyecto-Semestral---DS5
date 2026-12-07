using System.Data;
using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    /// <summary>
    /// Consultas y transacciones de envíos. Respeta las mismas reglas del Proyecto #1:
    /// - Registrar un envío escribe en Envios + Paquetes + SeguimientoEnvio en UNA transacción.
    /// - Cancelar solo si sigue "Registrado".
    /// </summary>
    public class EnviosRepository
    {
        private readonly Db db;

        public EnviosRepository(Db db)
        {
            this.db = db;
        }

        // ------------------------------------------------------------------
        // LISTADO (vista vw_PanelEnvios)
        // ------------------------------------------------------------------
        public async Task<List<EnvioResumenDto>> ListarAsync(string filtro, string estado, DateTime? desde, DateTime? hasta)
        {
            List<EnvioResumenDto> lista = new List<EnvioResumenDto>();

            string sql =
                "SELECT IdEnvio, Guia, FechaRegistro, Remitente, Destinatario, Provincia, ZonaDestino, " +
                "SucursalOrigen, SucursalDestino, Servicio, Repartidor, NumPaquetes, PesoTotalKg, " +
                "CostoEnvio, MontoContraEntrega, EstadoActual " +
                "FROM vw_PanelEnvios " +
                "WHERE (Guia LIKE @filtro OR Remitente LIKE @filtro OR Destinatario LIKE @filtro OR EstadoActual LIKE @filtro) " +
                "AND (@estado IS NULL OR EstadoActual = @estado) " +
                "AND (@desde IS NULL OR FechaRegistro >= @desde) " +
                "AND (@hasta IS NULL OR FechaRegistro < @hasta) " +
                "ORDER BY IdEnvio DESC";

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(sql, conexion);
            cmd.Parameters.AddWithValue("@filtro", "%" + (filtro ?? "").Trim() + "%");
            cmd.Parameters.Add("@estado", SqlDbType.VarChar, 20).Value = Db.ValorONulo(Db.TextoONulo(estado));
            cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = Db.ValorONulo(desde?.Date);
            // "hasta" incluye todo ese día: se compara con el día siguiente a las 00:00
            cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = Db.ValorONulo(hasta?.Date.AddDays(1));

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(LeerResumen(lector));
            }
            return lista;
        }

        /// <summary>Envíos entregados con contra entrega que el repartidor aún no ha liquidado.</summary>
        public async Task<List<EnvioResumenDto>> ListarPorLiquidarAsync()
        {
            List<EnvioResumenDto> lista = new List<EnvioResumenDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT v.IdEnvio, v.Guia, v.FechaRegistro, v.Remitente, v.Destinatario, v.Provincia, v.ZonaDestino, " +
                "v.SucursalOrigen, v.SucursalDestino, v.Servicio, v.Repartidor, v.NumPaquetes, v.PesoTotalKg, " +
                "v.CostoEnvio, v.MontoContraEntrega, v.EstadoActual " +
                "FROM vw_PanelEnvios v INNER JOIN Envios e ON e.IdEnvio = v.IdEnvio " +
                "WHERE e.EstadoActual = 'Entregado' AND e.MontoContraEntrega > 0 AND e.EfectivoLiquidado = 0 " +
                "ORDER BY v.Repartidor, v.IdEnvio", conexion);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(LeerResumen(lector));
            }
            return lista;
        }

        private static EnvioResumenDto LeerResumen(SqlDataReader lector)
        {
            return new EnvioResumenDto
            {
                IdEnvio = (int)lector["IdEnvio"],
                Guia = (string)lector["Guia"],
                FechaRegistro = (DateTime)lector["FechaRegistro"],
                Remitente = (string)lector["Remitente"],
                Destinatario = (string)lector["Destinatario"],
                Provincia = (string)lector["Provincia"],
                ZonaDestino = (string)lector["ZonaDestino"],
                SucursalOrigen = (string)lector["SucursalOrigen"],
                SucursalDestino = (string)lector["SucursalDestino"],
                Servicio = (string)lector["Servicio"],
                Repartidor = (string)lector["Repartidor"],
                NumPaquetes = Convert.ToInt32(lector["NumPaquetes"]),
                PesoTotalKg = Convert.ToDecimal(lector["PesoTotalKg"]),
                CostoEnvio = (decimal)lector["CostoEnvio"],
                MontoContraEntrega = (decimal)lector["MontoContraEntrega"],
                EstadoActual = (string)lector["EstadoActual"]
            };
        }

        // ------------------------------------------------------------------
        // DETALLE (por id o por número de guía)
        // ------------------------------------------------------------------
        public Task<EnvioDetalleDto> ObtenerPorIdAsync(int id)
        {
            return ObtenerDetalleAsync(id, null);
        }

        public Task<EnvioDetalleDto> ObtenerPorGuiaAsync(string guia)
        {
            return ObtenerDetalleAsync(null, guia);
        }

        private async Task<EnvioDetalleDto> ObtenerDetalleAsync(int? id, string guia)
        {
            string sql =
                "SELECT e.IdEnvio, e.Guia, e.FechaRegistro, e.FechaEntrega, e.EstadoActual, e.CostoEnvio, " +
                "e.MontoContraEntrega, e.EfectivoLiquidado, e.Observaciones, " +
                "e.IdRemitente, r.Nombre + ' ' + r.Apellido AS Remitente, r.Cedula AS CedulaRemitente, " +
                "r.Telefono AS TelefonoRemitente, " +
                "e.IdDestinatario, d.Nombre + ' ' + d.Apellido AS Destinatario, d.Telefono AS TelefonoDestinatario, " +
                "d.DireccionExacta, z.IdZona AS IdZonaDestino, z.Nombre AS ZonaDestino, z.Provincia, " +
                "e.IdSucursalOrigen, so.Nombre AS SucursalOrigen, e.IdSucursalDestino, sd.Nombre AS SucursalDestino, " +
                "e.IdServicio, s.Nombre AS Servicio, s.DiasEstimados, " +
                "e.IdRepartidor, ISNULL(rp.Nombre + ' ' + rp.Apellido, 'Sin asignar') AS Repartidor " +
                "FROM Envios e " +
                "INNER JOIN Remitentes r     ON r.IdRemitente    = e.IdRemitente " +
                "INNER JOIN Destinatarios d  ON d.IdDestinatario = e.IdDestinatario " +
                "INNER JOIN Zonas z          ON z.IdZona         = d.IdZona " +
                "INNER JOIN TiposServicio s  ON s.IdServicio     = e.IdServicio " +
                "INNER JOIN Sucursales so    ON so.IdSucursal    = e.IdSucursalOrigen " +
                "INNER JOIN Sucursales sd    ON sd.IdSucursal    = e.IdSucursalDestino " +
                "LEFT JOIN Repartidores rp   ON rp.IdRepartidor  = e.IdRepartidor " +
                "WHERE (@id IS NULL OR e.IdEnvio = @id) AND (@guia IS NULL OR e.Guia = @guia)";

            using SqlConnection conexion = await db.AbrirConexionAsync();
            EnvioDetalleDto envio = null;

            using (SqlCommand cmd = new SqlCommand(sql, conexion))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Db.ValorONulo(id);
                cmd.Parameters.Add("@guia", SqlDbType.VarChar, 20).Value = Db.ValorONulo(Db.TextoONulo(guia));

                using SqlDataReader lector = await cmd.ExecuteReaderAsync();
                if (await lector.ReadAsync())
                {
                    envio = new EnvioDetalleDto
                    {
                        IdEnvio = (int)lector["IdEnvio"],
                        Guia = (string)lector["Guia"],
                        FechaRegistro = (DateTime)lector["FechaRegistro"],
                        FechaEntrega = lector["FechaEntrega"] as DateTime?,
                        EstadoActual = (string)lector["EstadoActual"],
                        CostoEnvio = (decimal)lector["CostoEnvio"],
                        MontoContraEntrega = (decimal)lector["MontoContraEntrega"],
                        EfectivoLiquidado = (bool)lector["EfectivoLiquidado"],
                        Observaciones = lector["Observaciones"] as string,
                        IdRemitente = (int)lector["IdRemitente"],
                        Remitente = (string)lector["Remitente"],
                        CedulaRemitente = (string)lector["CedulaRemitente"],
                        TelefonoRemitente = (string)lector["TelefonoRemitente"],
                        IdDestinatario = (int)lector["IdDestinatario"],
                        Destinatario = (string)lector["Destinatario"],
                        TelefonoDestinatario = (string)lector["TelefonoDestinatario"],
                        DireccionExacta = (string)lector["DireccionExacta"],
                        IdZonaDestino = (int)lector["IdZonaDestino"],
                        ZonaDestino = (string)lector["ZonaDestino"],
                        Provincia = (string)lector["Provincia"],
                        IdSucursalOrigen = (int)lector["IdSucursalOrigen"],
                        SucursalOrigen = (string)lector["SucursalOrigen"],
                        IdSucursalDestino = (int)lector["IdSucursalDestino"],
                        SucursalDestino = (string)lector["SucursalDestino"],
                        IdServicio = (int)lector["IdServicio"],
                        Servicio = (string)lector["Servicio"],
                        DiasEstimados = (int)lector["DiasEstimados"],
                        IdRepartidor = lector["IdRepartidor"] as int?,
                        Repartidor = (string)lector["Repartidor"]
                    };
                }
            }

            if (envio == null)
            {
                return null;
            }

            // Paquetes del envío (segunda consulta en la misma conexión)
            using (SqlCommand cmdPaquetes = new SqlCommand(
                "SELECT IdPaquete, Descripcion, PesoKg, ValorDeclarado, Fragil FROM Paquetes " +
                "WHERE IdEnvio = @id ORDER BY IdPaquete", conexion))
            {
                cmdPaquetes.Parameters.AddWithValue("@id", envio.IdEnvio);

                using SqlDataReader lector = await cmdPaquetes.ExecuteReaderAsync();
                while (await lector.ReadAsync())
                {
                    envio.Paquetes.Add(new PaqueteDto
                    {
                        IdPaquete = (int)lector["IdPaquete"],
                        Descripcion = (string)lector["Descripcion"],
                        PesoKg = (decimal)lector["PesoKg"],
                        ValorDeclarado = (decimal)lector["ValorDeclarado"],
                        Fragil = (bool)lector["Fragil"]
                    });
                }
            }

            return envio;
        }

        // ------------------------------------------------------------------
        // REGISTRAR ENVÍO (transacción: Envios + Paquetes + SeguimientoEnvio)
        // ------------------------------------------------------------------
        public async Task<EnvioCreadoDto> CrearAsync(EnvioCrearDto dto, decimal costo, int idUsuario)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlTransaction transaccion = conexion.BeginTransaction();

            try
            {
                int idEnvio;
                using (SqlCommand cmdEnvio = new SqlCommand(
                    "INSERT INTO Envios (IdRemitente, IdDestinatario, IdSucursalOrigen, IdSucursalDestino, " +
                    "IdServicio, CostoEnvio, MontoContraEntrega, Observaciones) " +
                    "VALUES (@rem, @des, @orig, @dest, @serv, @costo, @contra, @obs); " +
                    "SELECT CAST(SCOPE_IDENTITY() AS INT);", conexion, transaccion))
                {
                    cmdEnvio.Parameters.AddWithValue("@rem", dto.IdRemitente);
                    cmdEnvio.Parameters.AddWithValue("@des", dto.IdDestinatario);
                    cmdEnvio.Parameters.AddWithValue("@orig", dto.IdSucursalOrigen);
                    cmdEnvio.Parameters.AddWithValue("@dest", dto.IdSucursalDestino);
                    cmdEnvio.Parameters.AddWithValue("@serv", dto.IdServicio);
                    cmdEnvio.Parameters.AddWithValue("@costo", costo);
                    cmdEnvio.Parameters.AddWithValue("@contra", dto.MontoContraEntrega);
                    cmdEnvio.Parameters.AddWithValue("@obs", Db.ValorONulo(Db.TextoONulo(dto.Observaciones)));
                    idEnvio = Convert.ToInt32(await cmdEnvio.ExecuteScalarAsync());
                }

                foreach (PaqueteNuevoDto paquete in dto.Paquetes)
                {
                    using SqlCommand cmdPaquete = new SqlCommand(
                        "INSERT INTO Paquetes (IdEnvio, Descripcion, PesoKg, ValorDeclarado, Fragil) " +
                        "VALUES (@envio, @desc, @peso, @valor, @fragil)", conexion, transaccion);
                    cmdPaquete.Parameters.AddWithValue("@envio", idEnvio);
                    cmdPaquete.Parameters.AddWithValue("@desc", paquete.Descripcion.Trim());
                    cmdPaquete.Parameters.AddWithValue("@peso", paquete.PesoKg);
                    cmdPaquete.Parameters.AddWithValue("@valor", paquete.ValorDeclarado);
                    cmdPaquete.Parameters.AddWithValue("@fragil", paquete.Fragil);
                    await cmdPaquete.ExecuteNonQueryAsync();
                }

                using (SqlCommand cmdSeguimiento = new SqlCommand(
                    "INSERT INTO SeguimientoEnvio (IdEnvio, Estado, IdSucursal, IdUsuario) " +
                    "VALUES (@envio, 'Registrado', @suc, @usuario)", conexion, transaccion))
                {
                    cmdSeguimiento.Parameters.AddWithValue("@envio", idEnvio);
                    cmdSeguimiento.Parameters.AddWithValue("@suc", dto.IdSucursalOrigen);
                    cmdSeguimiento.Parameters.AddWithValue("@usuario", idUsuario);
                    await cmdSeguimiento.ExecuteNonQueryAsync();
                }

                string guia;
                using (SqlCommand cmdGuia = new SqlCommand(
                    "SELECT Guia FROM Envios WHERE IdEnvio = @envio", conexion, transaccion))
                {
                    cmdGuia.Parameters.AddWithValue("@envio", idEnvio);
                    guia = (string)await cmdGuia.ExecuteScalarAsync();
                }

                transaccion.Commit();
                return new EnvioCreadoDto { IdEnvio = idEnvio, Guia = guia, CostoEnvio = costo };
            }
            catch
            {
                transaccion.Rollback();   // si algo falla no se guarda nada
                throw;
            }
        }

        // ------------------------------------------------------------------
        // EDITAR (solo contra entrega y observaciones, mientras siga "Registrado")
        // ------------------------------------------------------------------
        public async Task<bool> ActualizarAsync(int id, EnvioEditarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "UPDATE Envios SET MontoContraEntrega = @contra, Observaciones = @obs " +
                "WHERE IdEnvio = @id AND EstadoActual = 'Registrado'", conexion);
            cmd.Parameters.AddWithValue("@contra", dto.MontoContraEntrega);
            cmd.Parameters.AddWithValue("@obs", Db.ValorONulo(Db.TextoONulo(dto.Observaciones)));
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // ------------------------------------------------------------------
        // CANCELAR (transacción: Envios + SeguimientoEnvio). Solo si está "Registrado".
        // ------------------------------------------------------------------
        public async Task<bool> CancelarAsync(int idEnvio, int idUsuario)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlTransaction transaccion = conexion.BeginTransaction();

            try
            {
                using (SqlCommand cmdUpdate = new SqlCommand(
                    "UPDATE Envios SET EstadoActual = 'Cancelado' WHERE IdEnvio = @id AND EstadoActual = 'Registrado'",
                    conexion, transaccion))
                {
                    cmdUpdate.Parameters.AddWithValue("@id", idEnvio);
                    if (await cmdUpdate.ExecuteNonQueryAsync() == 0)
                    {
                        transaccion.Rollback();
                        return false;
                    }
                }

                using (SqlCommand cmdSeguimiento = new SqlCommand(
                    "INSERT INTO SeguimientoEnvio (IdEnvio, Estado, IdUsuario, Nota) " +
                    "VALUES (@id, 'Cancelado', @usuario, 'Envio cancelado')", conexion, transaccion))
                {
                    cmdSeguimiento.Parameters.AddWithValue("@id", idEnvio);
                    cmdSeguimiento.Parameters.AddWithValue("@usuario", idUsuario);
                    await cmdSeguimiento.ExecuteNonQueryAsync();
                }

                transaccion.Commit();
                return true;
            }
            catch
            {
                transaccion.Rollback();
                throw;
            }
        }

        // ------------------------------------------------------------------
        // LIQUIDAR EFECTIVO CONTRA ENTREGA (el repartidor entregó el dinero)
        // ------------------------------------------------------------------
        public async Task<bool> LiquidarEfectivoAsync(int idEnvio)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "UPDATE Envios SET EfectivoLiquidado = 1 " +
                "WHERE IdEnvio = @id AND EstadoActual = 'Entregado' AND MontoContraEntrega > 0 AND EfectivoLiquidado = 0",
                conexion);
            cmd.Parameters.AddWithValue("@id", idEnvio);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // ------------------------------------------------------------------
        // DATOS PARA NOTIFICACIONES
        // ------------------------------------------------------------------
        /// <summary>Envíos que siguen en proceso + los entregados en las últimas 24 horas.</summary>
        public async Task<List<EnvioAlertaDto>> ListarParaAlertasAsync()
        {
            List<EnvioAlertaDto> lista = new List<EnvioAlertaDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT e.IdEnvio, e.Guia, e.EstadoActual, e.FechaRegistro, e.FechaEntrega, " +
                "s.Nombre AS Servicio, s.DiasEstimados, d.Nombre + ' ' + d.Apellido AS Destinatario " +
                "FROM Envios e " +
                "INNER JOIN TiposServicio s ON s.IdServicio = e.IdServicio " +
                "INNER JOIN Destinatarios d ON d.IdDestinatario = e.IdDestinatario " +
                "WHERE e.EstadoActual IN ('Registrado','En tránsito','En sucursal destino','En reparto','Intento fallido') " +
                "   OR (e.EstadoActual = 'Entregado' AND e.FechaEntrega >= DATEADD(HOUR, -24, GETDATE())) " +
                "ORDER BY e.FechaRegistro", conexion);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(new EnvioAlertaDto
                {
                    IdEnvio = (int)lector["IdEnvio"],
                    Guia = (string)lector["Guia"],
                    EstadoActual = (string)lector["EstadoActual"],
                    FechaRegistro = (DateTime)lector["FechaRegistro"],
                    FechaEntrega = lector["FechaEntrega"] as DateTime?,
                    Servicio = (string)lector["Servicio"],
                    DiasEstimados = (int)lector["DiasEstimados"],
                    Destinatario = (string)lector["Destinatario"]
                });
            }
            return lista;
        }

        /// <summary>Lee la vista vw_EfectivoPorLiquidar del Proyecto #1.</summary>
        public async Task<List<EfectivoPendienteDto>> ListarEfectivoPorLiquidarAsync()
        {
            List<EfectivoPendienteDto> lista = new List<EfectivoPendienteDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT IdRepartidor, Repartidor, EntregasPendientes, EfectivoPorLiquidar " +
                "FROM vw_EfectivoPorLiquidar ORDER BY EfectivoPorLiquidar DESC", conexion);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(new EfectivoPendienteDto
                {
                    IdRepartidor = (int)lector["IdRepartidor"],
                    Repartidor = (string)lector["Repartidor"],
                    EntregasPendientes = Convert.ToInt32(lector["EntregasPendientes"]),
                    EfectivoPorLiquidar = Convert.ToDecimal(lector["EfectivoPorLiquidar"])
                });
            }
            return lista;
        }
    }
}
