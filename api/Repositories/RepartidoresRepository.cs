using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    public class RepartidoresRepository
    {
        private readonly Db db;

        public RepartidoresRepository(Db db)
        {
            this.db = db;
        }

        private const string SelectBase =
            "SELECT r.IdRepartidor, r.Nombre, r.Apellido, r.Cedula, r.Telefono, r.Vehiculo, " +
            "r.IdSucursal, s.Nombre AS Sucursal, r.Activo " +
            "FROM Repartidores r INNER JOIN Sucursales s ON s.IdSucursal = r.IdSucursal ";

        public async Task<List<RepartidorDto>> ListarAsync(bool soloActivos)
        {
            List<RepartidorDto> lista = new List<RepartidorDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase +
                "WHERE (@soloActivos = 0 OR r.Activo = 1) ORDER BY r.Nombre, r.Apellido", conexion);
            cmd.Parameters.AddWithValue("@soloActivos", soloActivos);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(Leer(lector));
            }
            return lista;
        }

        public async Task<RepartidorDto> ObtenerAsync(int id)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase + "WHERE r.IdRepartidor = @id", conexion);
            cmd.Parameters.AddWithValue("@id", id);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            return await lector.ReadAsync() ? Leer(lector) : null;
        }

        public async Task<int> CrearAsync(RepartidorGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "INSERT INTO Repartidores (Nombre, Apellido, Cedula, Telefono, Vehiculo, IdSucursal, Activo) " +
                "VALUES (@nom, @ape, @ced, @tel, @veh, @suc, @activo); SELECT CAST(SCOPE_IDENTITY() AS INT);",
                conexion);
            AgregarParametros(cmd, dto);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> ActualizarAsync(int id, RepartidorGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "UPDATE Repartidores SET Nombre = @nom, Apellido = @ape, Cedula = @ced, Telefono = @tel, " +
                "Vehiculo = @veh, IdSucursal = @suc, Activo = @activo WHERE IdRepartidor = @id", conexion);
            AgregarParametros(cmd, dto);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public Task<ResultadoEliminacion> EliminarAsync(int id)
        {
            return db.EliminarODesactivarAsync("Repartidores", "IdRepartidor", "Activo", id);
        }

        private static void AgregarParametros(SqlCommand cmd, RepartidorGuardarDto dto)
        {
            cmd.Parameters.AddWithValue("@nom", dto.Nombre.Trim());
            cmd.Parameters.AddWithValue("@ape", dto.Apellido.Trim());
            cmd.Parameters.AddWithValue("@ced", dto.Cedula.Trim());
            cmd.Parameters.AddWithValue("@tel", dto.Telefono.Trim());
            cmd.Parameters.AddWithValue("@veh", dto.Vehiculo.Trim());
            cmd.Parameters.AddWithValue("@suc", dto.IdSucursal);
            cmd.Parameters.AddWithValue("@activo", dto.Activo);
        }

        private static RepartidorDto Leer(SqlDataReader lector)
        {
            return new RepartidorDto
            {
                IdRepartidor = (int)lector["IdRepartidor"],
                Nombre = (string)lector["Nombre"],
                Apellido = (string)lector["Apellido"],
                Cedula = (string)lector["Cedula"],
                Telefono = (string)lector["Telefono"],
                Vehiculo = (string)lector["Vehiculo"],
                IdSucursal = (int)lector["IdSucursal"],
                Sucursal = (string)lector["Sucursal"],
                Activo = (bool)lector["Activo"]
            };
        }
    }
}
