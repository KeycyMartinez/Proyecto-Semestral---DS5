using System.Data;
using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    public class UsuariosRepository
    {
        private readonly Db db;

        public UsuariosRepository(Db db)
        {
            this.db = db;
        }

        private const string SelectBase =
            "SELECT IdUsuario, NombreUsuario, NombreCompleto, Rol, Activo, FechaCreacion FROM Usuarios ";

        /// <summary>
        /// Comprueba usuario y contraseña EXACTAMENTE igual que el login de Windows Forms:
        /// HASHBYTES('SHA2_256', @password) con el parámetro tipo VARCHAR.
        /// Si se enviara como NVARCHAR el hash sería distinto y nadie podría entrar.
        /// Devuelve null si los datos no coinciden o el usuario está inactivo.
        /// </summary>
        public async Task<UsuarioDto> ValidarCredencialesAsync(string nombreUsuario, string contrasena)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase +
                "WHERE NombreUsuario = @usuario AND Contrasena = HASHBYTES('SHA2_256', @password) AND Activo = 1",
                conexion);

            cmd.Parameters.Add("@usuario", SqlDbType.VarChar, 30).Value = nombreUsuario.Trim();
            cmd.Parameters.Add("@password", SqlDbType.VarChar, 100).Value = contrasena;

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            return await lector.ReadAsync() ? Leer(lector) : null;
        }

        /// <summary>Id de un usuario por su nombre (para registrar intentos fallidos en la bitácora).</summary>
        public async Task<int?> ObtenerIdPorNombreAsync(string nombreUsuario)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand("SELECT IdUsuario FROM Usuarios WHERE NombreUsuario = @usuario", conexion);
            cmd.Parameters.Add("@usuario", SqlDbType.VarChar, 30).Value = nombreUsuario.Trim();

            object resultado = await cmd.ExecuteScalarAsync();
            return resultado == null ? null : Convert.ToInt32(resultado);
        }

        public async Task<List<UsuarioDto>> ListarAsync(string filtro)
        {
            List<UsuarioDto> lista = new List<UsuarioDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase +
                "WHERE NombreUsuario LIKE @filtro OR NombreCompleto LIKE @filtro OR Rol LIKE @filtro " +
                "ORDER BY NombreUsuario", conexion);
            cmd.Parameters.AddWithValue("@filtro", "%" + (filtro ?? "").Trim() + "%");

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(Leer(lector));
            }
            return lista;
        }

        public async Task<UsuarioDto> ObtenerAsync(int id)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(SelectBase + "WHERE IdUsuario = @id", conexion);
            cmd.Parameters.AddWithValue("@id", id);

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            return await lector.ReadAsync() ? Leer(lector) : null;
        }

        public async Task<int> CrearAsync(UsuarioGuardarDto dto)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "INSERT INTO Usuarios (NombreUsuario, Contrasena, NombreCompleto, Rol, Activo) " +
                "VALUES (@usuario, HASHBYTES('SHA2_256', @password), @nombre, @rol, @activo); " +
                "SELECT CAST(SCOPE_IDENTITY() AS INT);", conexion);

            cmd.Parameters.Add("@usuario", SqlDbType.VarChar, 30).Value = dto.NombreUsuario.Trim();
            cmd.Parameters.Add("@password", SqlDbType.VarChar, 100).Value = dto.Contrasena;
            cmd.Parameters.Add("@nombre", SqlDbType.VarChar, 80).Value = dto.NombreCompleto.Trim();
            cmd.Parameters.Add("@rol", SqlDbType.VarChar, 15).Value = dto.Rol;
            cmd.Parameters.Add("@activo", SqlDbType.Bit).Value = dto.Activo;

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> ActualizarAsync(int id, UsuarioGuardarDto dto)
        {
            bool cambiarContrasena = !string.IsNullOrEmpty(dto.Contrasena);

            string sql = "UPDATE Usuarios SET NombreUsuario = @usuario, NombreCompleto = @nombre, " +
                         "Rol = @rol, Activo = @activo";
            if (cambiarContrasena)
            {
                sql += ", Contrasena = HASHBYTES('SHA2_256', @password)";
            }
            sql += " WHERE IdUsuario = @id";

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(sql, conexion);
            cmd.Parameters.Add("@usuario", SqlDbType.VarChar, 30).Value = dto.NombreUsuario.Trim();
            cmd.Parameters.Add("@nombre", SqlDbType.VarChar, 80).Value = dto.NombreCompleto.Trim();
            cmd.Parameters.Add("@rol", SqlDbType.VarChar, 15).Value = dto.Rol;
            cmd.Parameters.Add("@activo", SqlDbType.Bit).Value = dto.Activo;
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
            if (cambiarContrasena)
            {
                cmd.Parameters.Add("@password", SqlDbType.VarChar, 100).Value = dto.Contrasena;
            }

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public Task<ResultadoEliminacion> EliminarAsync(int id)
        {
            return db.EliminarODesactivarAsync("Usuarios", "IdUsuario", "Activo", id);
        }

        private static UsuarioDto Leer(SqlDataReader lector)
        {
            return new UsuarioDto
            {
                IdUsuario = (int)lector["IdUsuario"],
                NombreUsuario = (string)lector["NombreUsuario"],
                NombreCompleto = (string)lector["NombreCompleto"],
                Rol = (string)lector["Rol"],
                Activo = (bool)lector["Activo"],
                FechaCreacion = (DateTime)lector["FechaCreacion"]
            };
        }
    }
}
