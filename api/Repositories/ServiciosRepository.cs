using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    public class ServiciosRepository
    {
        private readonly Db db;

        public ServiciosRepository(Db db)
        {
            this.db = db;
        }

        public async Task<List<ServicioDto>> ListarAsync(bool soloActivos)
        {
            List<ServicioDto> lista = new List<ServicioDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT IdServicio, Nombre, PrecioPorKg, DiasEstimados, Activo FROM TiposServicio " +
                "WHERE (@soloActivos = 0 OR Activo = 1) ORDER BY PrecioPorKg", conexion);
            cmd.Parameters.AddWithValue("@soloActivos", soloActivos);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(Leer(lector));
            }
            return lista;
        }

        public async Task<ServicioDto> ObtenerAsync(int id)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT IdServicio, Nombre, PrecioPorKg, DiasEstimados, Activo FROM TiposServicio WHERE IdServicio = @id",
                conexion);
            cmd.Parameters.AddWithValue("@id", id);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            return await lector.ReadAsync() ? Leer(lector) : null;
        }

        public async Task<int> CrearAsync(ServicioGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "INSERT INTO TiposServicio (Nombre, PrecioPorKg, DiasEstimados, Activo) " +
                "VALUES (@nom, @precio, @dias, @activo); SELECT CAST(SCOPE_IDENTITY() AS INT);", conexion);
            AgregarParametros(cmd, dto);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> ActualizarAsync(int id, ServicioGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "UPDATE TiposServicio SET Nombre = @nom, PrecioPorKg = @precio, DiasEstimados = @dias, Activo = @activo " +
                "WHERE IdServicio = @id", conexion);
            AgregarParametros(cmd, dto);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public Task<ResultadoEliminacion> EliminarAsync(int id)
        {
            return db.EliminarODesactivarAsync("TiposServicio", "IdServicio", "Activo", id);
        }

        private static void AgregarParametros(SqlCommand cmd, ServicioGuardarDto dto)
        {
            cmd.Parameters.AddWithValue("@nom", dto.Nombre.Trim());
            cmd.Parameters.AddWithValue("@precio", dto.PrecioPorKg);
            cmd.Parameters.AddWithValue("@dias", dto.DiasEstimados);
            cmd.Parameters.AddWithValue("@activo", dto.Activo);
        }

        private static ServicioDto Leer(SqlDataReader lector)
        {
            return new ServicioDto
            {
                IdServicio = (int)lector["IdServicio"],
                Nombre = (string)lector["Nombre"],
                PrecioPorKg = (decimal)lector["PrecioPorKg"],
                DiasEstimados = (int)lector["DiasEstimados"],
                Activo = (bool)lector["Activo"]
            };
        }
    }
}
