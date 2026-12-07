using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    public class SucursalesRepository
    {
        private readonly Db db;

        public SucursalesRepository(Db db)
        {
            this.db = db;
        }

        private const string SelectBase =
            "SELECT s.IdSucursal, s.Nombre, s.IdZona, z.Nombre AS Zona, z.Provincia, " +
            "s.Direccion, s.Telefono, s.Encargado, s.Activa " +
            "FROM Sucursales s INNER JOIN Zonas z ON z.IdZona = s.IdZona ";

        public async Task<List<SucursalDto>> ListarAsync(bool soloActivas)
        {
            List<SucursalDto> lista = new List<SucursalDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase +
                "WHERE (@soloActivas = 0 OR s.Activa = 1) ORDER BY s.Nombre", conexion);
            cmd.Parameters.AddWithValue("@soloActivas", soloActivas);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(Leer(lector));
            }
            return lista;
        }

        public async Task<SucursalDto> ObtenerAsync(int id)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase + "WHERE s.IdSucursal = @id", conexion);
            cmd.Parameters.AddWithValue("@id", id);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            return await lector.ReadAsync() ? Leer(lector) : null;
        }

        public async Task<int> CrearAsync(SucursalGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "INSERT INTO Sucursales (Nombre, IdZona, Direccion, Telefono, Encargado, Activa) " +
                "VALUES (@nom, @zona, @dir, @tel, @enc, @activa); SELECT CAST(SCOPE_IDENTITY() AS INT);", conexion);
            AgregarParametros(cmd, dto);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> ActualizarAsync(int id, SucursalGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "UPDATE Sucursales SET Nombre = @nom, IdZona = @zona, Direccion = @dir, Telefono = @tel, " +
                "Encargado = @enc, Activa = @activa WHERE IdSucursal = @id", conexion);
            AgregarParametros(cmd, dto);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public Task<ResultadoEliminacion> EliminarAsync(int id)
        {
            return db.EliminarODesactivarAsync("Sucursales", "IdSucursal", "Activa", id);
        }

        private static void AgregarParametros(SqlCommand cmd, SucursalGuardarDto dto)
        {
            cmd.Parameters.AddWithValue("@nom", dto.Nombre.Trim());
            cmd.Parameters.AddWithValue("@zona", dto.IdZona);
            cmd.Parameters.AddWithValue("@dir", dto.Direccion.Trim());
            cmd.Parameters.AddWithValue("@tel", dto.Telefono.Trim());
            cmd.Parameters.AddWithValue("@enc", dto.Encargado.Trim());
            cmd.Parameters.AddWithValue("@activa", dto.Activa);
        }

        private static SucursalDto Leer(SqlDataReader lector)
        {
            int id = (int)lector["IdSucursal"];
            return new SucursalDto
            {
                IdSucursal = id,
                Nombre = NormalizarNombre(id, (string)lector["Nombre"]),
                IdZona = (int)lector["IdZona"],
                Zona = NormalizarTexto((string)lector["Zona"]),
                Provincia = NormalizarTexto((string)lector["Provincia"]),
                Direccion = NormalizarTexto((string)lector["Direccion"]),
                Telefono = (string)lector["Telefono"],
                Encargado = NormalizarTexto((string)lector["Encargado"]),
                Activa = (bool)lector["Activa"]
            };
        }

        private static string NormalizarNombre(int id, string nombre)
        {
            return id switch
            {
                1 => "Casa Matriz Panamá Centro",
                2 => "Sucursal San Miguelito",
                3 => "Sucursal Costa del Este",
                4 => "Sucursal Arraiján",
                5 => "Sucursal David",
                _ => NormalizarTexto(nombre)
            };
        }

        private static string NormalizarTexto(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return texto;
            return texto
                .Replace("Panama", "Panamá")
                .Replace("Arraijan", "Arraiján")
                .Replace("Colon", "Colón")
                .Replace("Chiriqui", "Chiriquí")
                .Replace("Diaz", "Díaz")
                .Replace("Cedeno", "Cedeño")
                .Replace("Obaldia", "Obaldía")
                .Replace("Americas", "Américas")
                .Replace("Via ", "Vía ");
        }
    }
}
