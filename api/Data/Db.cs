using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Data
{
    /// <summary>
    /// Punto único de conexión a SQL Server (equivale a ConexionBD del Proyecto #1).
    /// Cada repositorio pide una conexión, la usa dentro de un "using" y se cierra sola.
    /// </summary>
    public class Db
    {
        private readonly string cadenaConexion;

        public Db(IConfiguration configuracion)
        {
            cadenaConexion = configuracion.GetConnectionString("EnviosExpressDB");

            if (string.IsNullOrWhiteSpace(cadenaConexion))
            {
                throw new InvalidOperationException(
                    "Falta la cadena ConnectionStrings:EnviosExpressDB en appsettings.json");
            }
        }

        /// <summary>Crea y abre una conexión nueva.</summary>
        public async Task<SqlConnection> AbrirConexionAsync()
        {
            SqlConnection conexion = new SqlConnection(cadenaConexion);
            await conexion.OpenAsync();
            return conexion;
        }

        /// <summary>Convierte null en DBNull.Value para enviarlo como parámetro SQL.</summary>
        public static object ValorONulo(object valor)
        {
            return valor ?? DBNull.Value;
        }

        /// <summary>Quita espacios; si el texto queda vacío devuelve null (se guarda NULL en la BD).</summary>
        public static string TextoONulo(string texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        }

        /// <summary>
        /// Intenta borrar un registro. Si SQL Server lo impide porque tiene registros
        /// relacionados (error 547), se hace una baja lógica (Activo = 0) para no perder historial.
        /// IMPORTANTE: tabla y columnas vienen escritas en el código de cada repositorio,
        /// NUNCA de lo que escribe el usuario; el valor del usuario (id) va como parámetro.
        /// </summary>
        public async Task<ResultadoEliminacion> EliminarODesactivarAsync(
            string tabla, string columnaId, string columnaActivo, int id)
        {
            using SqlConnection conexion = await AbrirConexionAsync();

            using (SqlCommand existe = new SqlCommand(
                $"SELECT COUNT(*) FROM {tabla} WHERE {columnaId} = @id", conexion))
            {
                existe.Parameters.AddWithValue("@id", id);
                int cantidad = Convert.ToInt32(await existe.ExecuteScalarAsync());
                if (cantidad == 0)
                {
                    return ResultadoEliminacion.NoEncontrado;
                }
            }

            try
            {
                using SqlCommand borrar = new SqlCommand(
                    $"DELETE FROM {tabla} WHERE {columnaId} = @id", conexion);
                borrar.Parameters.AddWithValue("@id", id);
                await borrar.ExecuteNonQueryAsync();
                return ResultadoEliminacion.Eliminado;
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                using SqlCommand desactivar = new SqlCommand(
                    $"UPDATE {tabla} SET {columnaActivo} = 0 WHERE {columnaId} = @id", conexion);
                desactivar.Parameters.AddWithValue("@id", id);
                await desactivar.ExecuteNonQueryAsync();
                return ResultadoEliminacion.Desactivado;
            }
        }
    }

    public enum ResultadoEliminacion
    {
        NoEncontrado,
        Eliminado,
        Desactivado
    }
}
