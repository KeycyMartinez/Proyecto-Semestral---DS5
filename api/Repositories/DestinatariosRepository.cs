using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    public class DestinatariosRepository
    {
        private readonly Db db;

        public DestinatariosRepository(Db db)
        {
            this.db = db;
        }

        private const string SelectBase =
            "SELECT d.IdDestinatario, d.Nombre, d.Apellido, d.Telefono, d.IdZona, z.Provincia, " +
            "z.Nombre AS Zona, z.TarifaBase, d.DireccionExacta, d.Activo " +
            "FROM Destinatarios d INNER JOIN Zonas z ON z.IdZona = d.IdZona ";

        public async Task<List<DestinatarioDto>> ListarAsync(string filtro, bool soloActivos)
        {
            List<DestinatarioDto> lista = new List<DestinatarioDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase +
                "WHERE (d.Nombre LIKE @filtro OR d.Apellido LIKE @filtro OR d.Telefono LIKE @filtro OR z.Nombre LIKE @filtro) " +
                "AND (@soloActivos = 0 OR d.Activo = 1) " +
                "ORDER BY d.Apellido, d.Nombre", conexion);
            cmd.Parameters.AddWithValue("@filtro", "%" + (filtro ?? "").Trim() + "%");
            cmd.Parameters.AddWithValue("@soloActivos", soloActivos);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(Leer(lector));
            }
            return lista;
        }

        public async Task<DestinatarioDto> ObtenerAsync(int id)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase + "WHERE d.IdDestinatario = @id", conexion);
            cmd.Parameters.AddWithValue("@id", id);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            return await lector.ReadAsync() ? Leer(lector) : null;
        }

        public async Task<int> CrearAsync(DestinatarioGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "INSERT INTO Destinatarios (Nombre, Apellido, Telefono, IdZona, DireccionExacta, Activo) " +
                "VALUES (@nom, @ape, @tel, @zona, @dir, @activo); SELECT CAST(SCOPE_IDENTITY() AS INT);", conexion);
            AgregarParametros(cmd, dto);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> ActualizarAsync(int id, DestinatarioGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "UPDATE Destinatarios SET Nombre = @nom, Apellido = @ape, Telefono = @tel, IdZona = @zona, " +
                "DireccionExacta = @dir, Activo = @activo WHERE IdDestinatario = @id", conexion);
            AgregarParametros(cmd, dto);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public Task<ResultadoEliminacion> EliminarAsync(int id)
        {
            return db.EliminarODesactivarAsync("Destinatarios", "IdDestinatario", "Activo", id);
        }

        private static void AgregarParametros(SqlCommand cmd, DestinatarioGuardarDto dto)
        {
            cmd.Parameters.AddWithValue("@nom", dto.Nombre.Trim());
            cmd.Parameters.AddWithValue("@ape", dto.Apellido.Trim());
            cmd.Parameters.AddWithValue("@tel", dto.Telefono.Trim());
            cmd.Parameters.AddWithValue("@zona", dto.IdZona);
            cmd.Parameters.AddWithValue("@dir", dto.DireccionExacta.Trim());
            cmd.Parameters.AddWithValue("@activo", dto.Activo);
        }

        private static DestinatarioDto Leer(SqlDataReader lector)
        {
            int idZona = (int)lector["IdZona"];
            return new DestinatarioDto
            {
                IdDestinatario = (int)lector["IdDestinatario"],
                Nombre = NormalizarTexto((string)lector["Nombre"]),
                Apellido = NormalizarTexto((string)lector["Apellido"]),
                Telefono = (string)lector["Telefono"],
                IdZona = idZona,
                Provincia = NormalizarTexto((string)lector["Provincia"]),
                Zona = NormalizarTexto((string)lector["Zona"]),
                TarifaBase = (decimal)lector["TarifaBase"],
                DireccionExacta = NormalizarTexto((string)lector["DireccionExacta"]),
                Activo = (bool)lector["Activo"]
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
                .Replace("Cocle", "Coclé")
                .Replace("Penonome", "Penonomé")
                .Replace("Jimenez", "Jiménez")
                .Replace("Tomas", "Tomás")
                .Replace("Barria", "Barría")
                .Replace("Bolivar", "Bolívar")
                .Replace("Hector", "Héctor")
                .Replace("Duran", "Durán")
                .Replace("Pinzon", "Pinzón")
                .Replace("Oceano", "Océano");
        }
    }
}
