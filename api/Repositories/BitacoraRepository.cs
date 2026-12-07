using System.Data;
using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    /// <summary>
    /// Bitácora de acciones. Ahora la escribe la API (no el cliente), así queda registrado
    /// todo lo que se haga desde Windows Forms o desde el sitio web.
    /// Nunca se guardan contraseñas ni tokens.
    /// </summary>
    public class BitacoraRepository
    {
        private readonly Db db;
        private readonly ILogger<BitacoraRepository> logger;

        public BitacoraRepository(Db db, ILogger<BitacoraRepository> logger)
        {
            this.db = db;
            this.logger = logger;
        }

        public async Task RegistrarAsync(int idUsuario, string accion, string tabla, string detalle)
        {
            if (idUsuario <= 0)
            {
                return;
            }

            try
            {
                using SqlConnection conexion = await db.AbrirConexionAsync();
                using SqlCommand cmd = new SqlCommand(
                    "INSERT INTO Bitacora (IdUsuario, Accion, TablaAfectada, Detalle) " +
                    "VALUES (@usuario, @accion, @tabla, @detalle)", conexion);

                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = idUsuario;
                cmd.Parameters.Add("@accion", SqlDbType.VarChar, 30).Value = Recortar(accion, 30);
                cmd.Parameters.Add("@tabla", SqlDbType.VarChar, 30).Value = Db.ValorONulo(Recortar(tabla, 30));
                cmd.Parameters.Add("@detalle", SqlDbType.VarChar, 200).Value = Db.ValorONulo(Recortar(detalle, 200));
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                // Si la bitácora falla no se debe perder la operación principal; se deja en el log del servidor.
                logger.LogError(ex, "No se pudo registrar la bitácora ({Accion})", accion);
            }
        }

        public async Task<List<BitacoraDto>> ConsultarAsync(string usuario, string accion, DateTime? desde, DateTime? hasta)
        {
            List<BitacoraDto> lista = new List<BitacoraDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT TOP 1000 b.IdBitacora, u.NombreUsuario, u.NombreCompleto, b.Accion, b.TablaAfectada, " +
                "b.Detalle, b.FechaHora " +
                "FROM Bitacora b INNER JOIN Usuarios u ON u.IdUsuario = b.IdUsuario " +
                "WHERE (@usuario IS NULL OR u.NombreUsuario LIKE '%' + @usuario + '%') " +
                "AND (@accion IS NULL OR b.Accion = @accion) " +
                "AND (@desde IS NULL OR b.FechaHora >= @desde) " +
                "AND (@hasta IS NULL OR b.FechaHora < @hasta) " +
                "ORDER BY b.FechaHora DESC, b.IdBitacora DESC", conexion);

            cmd.Parameters.Add("@usuario", SqlDbType.VarChar, 30).Value = Db.ValorONulo(Db.TextoONulo(usuario));
            cmd.Parameters.Add("@accion", SqlDbType.VarChar, 30).Value = Db.ValorONulo(Db.TextoONulo(accion));
            cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = Db.ValorONulo(desde?.Date);
            cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = Db.ValorONulo(hasta?.Date.AddDays(1));

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(new BitacoraDto
                {
                    IdBitacora = (int)lector["IdBitacora"],
                    NombreUsuario = (string)lector["NombreUsuario"],
                    NombreCompleto = (string)lector["NombreCompleto"],
                    Accion = (string)lector["Accion"],
                    TablaAfectada = lector["TablaAfectada"] as string,
                    Detalle = lector["Detalle"] as string,
                    FechaHora = (DateTime)lector["FechaHora"]
                });
            }
            return lista;
        }

        private static string Recortar(string texto, int maximo)
        {
            if (string.IsNullOrEmpty(texto))
            {
                return texto;
            }
            return texto.Length <= maximo ? texto : texto.Substring(0, maximo);
        }
    }
}
