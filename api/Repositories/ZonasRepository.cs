using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    public class ZonasRepository
    {
        private readonly Db db;

        public ZonasRepository(Db db)
        {
            this.db = db;
        }

        public async Task<List<ZonaDto>> ListarAsync(bool soloActivas)
        {
            List<ZonaDto> lista = new List<ZonaDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT IdZona, Provincia, Nombre, TarifaBase, Activa FROM Zonas " +
                "WHERE (@soloActivas = 0 OR Activa = 1) ORDER BY Provincia, Nombre", conexion);
            cmd.Parameters.AddWithValue("@soloActivas", soloActivas);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(Leer(lector));
            }
            return lista;
        }

        public async Task<ZonaDto> ObtenerAsync(int id)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT IdZona, Provincia, Nombre, TarifaBase, Activa FROM Zonas WHERE IdZona = @id", conexion);
            cmd.Parameters.AddWithValue("@id", id);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            return await lector.ReadAsync() ? Leer(lector) : null;
        }

        public async Task<int> CrearAsync(ZonaGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "INSERT INTO Zonas (Provincia, Nombre, TarifaBase, Activa) VALUES (@prov, @nom, @tarifa, @activa); " +
                "SELECT CAST(SCOPE_IDENTITY() AS INT);", conexion);
            AgregarParametros(cmd, dto);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> ActualizarAsync(int id, ZonaGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "UPDATE Zonas SET Provincia = @prov, Nombre = @nom, TarifaBase = @tarifa, Activa = @activa " +
                "WHERE IdZona = @id", conexion);
            AgregarParametros(cmd, dto);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public Task<ResultadoEliminacion> EliminarAsync(int id)
        {
            return db.EliminarODesactivarAsync("Zonas", "IdZona", "Activa", id);
        }

        private static void AgregarParametros(SqlCommand cmd, ZonaGuardarDto dto)
        {
            cmd.Parameters.AddWithValue("@prov", dto.Provincia.Trim());
            cmd.Parameters.AddWithValue("@nom", dto.Nombre.Trim());
            cmd.Parameters.AddWithValue("@tarifa", dto.TarifaBase);
            cmd.Parameters.AddWithValue("@activa", dto.Activa);
        }

        private static ZonaDto Leer(SqlDataReader lector)
        {
            return new ZonaDto
            {
                IdZona = (int)lector["IdZona"],
                Provincia = Normalizar((string)lector["Provincia"]),
                Nombre = Normalizar((string)lector["Nombre"]),
                TarifaBase = (decimal)lector["TarifaBase"],
                Activa = (bool)lector["Activa"]
            };
        }

        private static string Normalizar(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return texto;
            return texto
                .Replace("Panama", "Panamá")
                .Replace("Arraijan", "Arraiján")
                .Replace("Colon", "Colón")
                .Replace("Chiriqui", "Chiriquí")
                .Replace("Cocle", "Coclé")
                .Replace("Penonome", "Penonomé");
        }
    }
}
