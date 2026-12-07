using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    /// <summary>Mismas consultas que RemitentesBD del Proyecto #1, ahora del lado del servidor.</summary>
    public class RemitentesRepository
    {
        private readonly Db db;

        public RemitentesRepository(Db db)
        {
            this.db = db;
        }

        private const string SelectBase =
            "SELECT IdRemitente, Cedula, Nombre, Apellido, Telefono, Correo, Direccion, FechaRegistro, Activo " +
            "FROM Remitentes ";

        public async Task<List<RemitenteDto>> ListarAsync(string filtro, bool soloActivos)
        {
            List<RemitenteDto> lista = new List<RemitenteDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase +
                "WHERE (Cedula LIKE @filtro OR Nombre LIKE @filtro OR Apellido LIKE @filtro) " +
                "AND (@soloActivos = 0 OR Activo = 1) " +
                "ORDER BY Apellido, Nombre", conexion);
            cmd.Parameters.AddWithValue("@filtro", "%" + (filtro ?? "").Trim() + "%");
            cmd.Parameters.AddWithValue("@soloActivos", soloActivos);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(Leer(lector));
            }
            return lista;
        }

        public async Task<RemitenteDto> ObtenerAsync(int id)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase + "WHERE IdRemitente = @id", conexion);
            cmd.Parameters.AddWithValue("@id", id);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            return await lector.ReadAsync() ? Leer(lector) : null;
        }

        public async Task<int> CrearAsync(RemitenteGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "INSERT INTO Remitentes (Cedula, Nombre, Apellido, Telefono, Correo, Direccion, Activo) " +
                "VALUES (@ced, @nom, @ape, @tel, @cor, @dir, @activo); SELECT CAST(SCOPE_IDENTITY() AS INT);",
                conexion);
            AgregarParametros(cmd, dto);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> ActualizarAsync(int id, RemitenteGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "UPDATE Remitentes SET Cedula = @ced, Nombre = @nom, Apellido = @ape, Telefono = @tel, " +
                "Correo = @cor, Direccion = @dir, Activo = @activo WHERE IdRemitente = @id", conexion);
            AgregarParametros(cmd, dto);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public Task<ResultadoEliminacion> EliminarAsync(int id)
        {
            return db.EliminarODesactivarAsync("Remitentes", "IdRemitente", "Activo", id);
        }

        private static void AgregarParametros(SqlCommand cmd, RemitenteGuardarDto dto)
        {
            cmd.Parameters.AddWithValue("@ced", dto.Cedula.Trim());
            cmd.Parameters.AddWithValue("@nom", dto.Nombre.Trim());
            cmd.Parameters.AddWithValue("@ape", dto.Apellido.Trim());
            cmd.Parameters.AddWithValue("@tel", dto.Telefono.Trim());
            cmd.Parameters.AddWithValue("@cor", Db.ValorONulo(Db.TextoONulo(dto.Correo)));
            cmd.Parameters.AddWithValue("@dir", dto.Direccion.Trim());
            cmd.Parameters.AddWithValue("@activo", dto.Activo);
        }

        private static RemitenteDto Leer(SqlDataReader lector)
        {
            return new RemitenteDto
            {
                IdRemitente = (int)lector["IdRemitente"],
                Cedula = (string)lector["Cedula"],
                Nombre = (string)lector["Nombre"],
                Apellido = (string)lector["Apellido"],
                Telefono = (string)lector["Telefono"],
                Correo = lector["Correo"] as string,   // puede ser NULL
                Direccion = (string)lector["Direccion"],
                FechaRegistro = (DateTime)lector["FechaRegistro"],
                Activo = (bool)lector["Activo"]
            };
        }
    }
}
