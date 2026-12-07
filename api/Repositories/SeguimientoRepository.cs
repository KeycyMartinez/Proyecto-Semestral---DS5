using System.Data;
using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    public class SeguimientoRepository
    {
        private readonly Db db;

        public SeguimientoRepository(Db db)
        {
            this.db = db;
        }

        public async Task<List<MovimientoDto>> HistorialAsync(int idEnvio)
        {
            List<MovimientoDto> lista = new List<MovimientoDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT sg.IdSeguimiento, sg.FechaHora, sg.Estado, ISNULL(su.Nombre, 'En camino') AS Sucursal, " +
                "u.NombreCompleto AS RegistradoPor, sg.Nota " +
                "FROM SeguimientoEnvio sg " +
                "INNER JOIN Usuarios u ON u.IdUsuario = sg.IdUsuario " +
                "LEFT JOIN Sucursales su ON su.IdSucursal = sg.IdSucursal " +
                "WHERE sg.IdEnvio = @id " +
                "ORDER BY sg.FechaHora, sg.IdSeguimiento", conexion);
            cmd.Parameters.AddWithValue("@id", idEnvio);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(new MovimientoDto
                {
                    IdSeguimiento = (int)lector["IdSeguimiento"],
                    FechaHora = (DateTime)lector["FechaHora"],
                    Estado = (string)lector["Estado"],
                    Sucursal = (string)lector["Sucursal"],
                    RegistradoPor = (string)lector["RegistradoPor"],
                    Nota = lector["Nota"] as string
                });
            }
            return lista;
        }

        /// <summary>
        /// Igual que SeguimientoBD.RegistrarMovimiento del Proyecto #1:
        /// actualiza Envios.EstadoActual e inserta el movimiento en UNA transacción.
        /// El UPDATE exige que el envío siga en @anterior (control de cambios simultáneos):
        /// si otro empleado lo cambió antes, se actualizan 0 filas y se devuelve false.
        /// </summary>
        public async Task<bool> RegistrarMovimientoAsync(int idEnvio, string estadoAnterior, string estadoNuevo,
                                                         int? idSucursal, int? idRepartidor, string nota, int idUsuario)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlTransaction transaccion = conexion.BeginTransaction();

            try
            {
                using (SqlCommand cmdUpdate = new SqlCommand(
                    "UPDATE Envios SET EstadoActual = @nuevo, " +
                    "IdRepartidor = COALESCE(@rep, IdRepartidor), " +
                    "FechaEntrega = CASE WHEN @nuevo = 'Entregado' THEN GETDATE() ELSE FechaEntrega END " +
                    "WHERE IdEnvio = @id AND EstadoActual = @anterior", conexion, transaccion))
                {
                    cmdUpdate.Parameters.Add("@nuevo", SqlDbType.VarChar, 20).Value = estadoNuevo;
                    cmdUpdate.Parameters.Add("@rep", SqlDbType.Int).Value = Db.ValorONulo(idRepartidor);
                    cmdUpdate.Parameters.Add("@id", SqlDbType.Int).Value = idEnvio;
                    cmdUpdate.Parameters.Add("@anterior", SqlDbType.VarChar, 20).Value = estadoAnterior;

                    if (await cmdUpdate.ExecuteNonQueryAsync() == 0)
                    {
                        transaccion.Rollback();
                        return false;
                    }
                }

                using (SqlCommand cmdInsert = new SqlCommand(
                    "INSERT INTO SeguimientoEnvio (IdEnvio, Estado, IdSucursal, IdUsuario, Nota) " +
                    "VALUES (@id, @estado, @suc, @usuario, @nota)", conexion, transaccion))
                {
                    cmdInsert.Parameters.Add("@id", SqlDbType.Int).Value = idEnvio;
                    cmdInsert.Parameters.Add("@estado", SqlDbType.VarChar, 20).Value = estadoNuevo;
                    cmdInsert.Parameters.Add("@suc", SqlDbType.Int).Value = Db.ValorONulo(idSucursal);
                    cmdInsert.Parameters.Add("@usuario", SqlDbType.Int).Value = idUsuario;
                    cmdInsert.Parameters.Add("@nota", SqlDbType.VarChar, 150).Value = Db.ValorONulo(Db.TextoONulo(nota));
                    await cmdInsert.ExecuteNonQueryAsync();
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
    }
}
