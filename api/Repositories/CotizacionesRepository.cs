using System.Data;
using EnviosExpress.API.Data;
using EnviosExpress.API.Dtos;
using Microsoft.Data.SqlClient;

namespace EnviosExpress.API.Repositories
{
    /// <summary>
    /// Guarda cada cotización con una COPIA de los valores usados (tarifa, precio por kg,
    /// tarifa por km, distancia...). Si mañana cambian las tarifas, la cotización emitida no cambia.
    /// Requiere la tabla Cotizaciones (script BaseDeDatos/01_Cotizaciones.sql).
    /// </summary>
    public class CotizacionesRepository
    {
        private readonly Db db;

        public CotizacionesRepository(Db db)
        {
            this.db = db;
        }

        public async Task<int> GuardarAsync(CotizacionResultadoDto c, int idUsuario)
        {
            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "INSERT INTO Cotizaciones (IdSucursalOrigen, IdZonaDestino, DireccionDestino, IdServicio, " +
                "PesoTotalKg, DistanciaKm, DuracionRutaMinutos, TarifaBaseAplicada, PrecioPorKgAplicado, " +
                "TarifaKmAplicada, CostoCalculado, FechaRecepcion, FechaEntregaEstimada, IdUsuario) " +
                "VALUES (@suc, @zona, @dir, @serv, @peso, @km, @min, @tarifa, @precioKg, @tarifaKm, @costo, " +
                "@recepcion, @estimada, @usuario); " +
                "SELECT CAST(SCOPE_IDENTITY() AS INT);", conexion);

            cmd.Parameters.Add("@suc", SqlDbType.Int).Value = c.IdSucursalOrigen;
            cmd.Parameters.Add("@zona", SqlDbType.Int).Value = c.IdZonaDestino;
            cmd.Parameters.Add("@dir", SqlDbType.VarChar, 200).Value = Db.ValorONulo(Db.TextoONulo(c.DireccionDestino));
            cmd.Parameters.Add("@serv", SqlDbType.Int).Value = c.IdServicio;
            cmd.Parameters.Add("@peso", SqlDbType.Decimal).Value = c.PesoKg;
            cmd.Parameters.Add("@km", SqlDbType.Decimal).Value = Db.ValorONulo(c.DistanciaKm);
            cmd.Parameters.Add("@min", SqlDbType.Int).Value = Db.ValorONulo(c.DuracionMinutos);
            cmd.Parameters.Add("@tarifa", SqlDbType.Decimal).Value = c.TarifaBase;
            cmd.Parameters.Add("@precioKg", SqlDbType.Decimal).Value = c.PrecioPorKg;
            cmd.Parameters.Add("@tarifaKm", SqlDbType.Decimal).Value = c.TarifaPorKm;
            cmd.Parameters.Add("@costo", SqlDbType.Decimal).Value = c.CostoTotal;
            cmd.Parameters.Add("@recepcion", SqlDbType.DateTime).Value = c.FechaRecepcion;
            cmd.Parameters.Add("@estimada", SqlDbType.DateTime).Value = c.FechaEstimada;
            cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = idUsuario;

            // SqlDbType.Decimal necesita precisión y escala para no redondear a entero
            foreach (SqlParameter parametro in cmd.Parameters)
            {
                if (parametro.SqlDbType == SqlDbType.Decimal)
                {
                    parametro.Precision = 10;
                    parametro.Scale = 2;
                }
            }

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<List<CotizacionHistorialDto>> ListarAsync(int cantidad)
        {
            List<CotizacionHistorialDto> lista = new List<CotizacionHistorialDto>();

            using SqlConnection conexion = await db.AbrirConexionAsync();
            using SqlCommand cmd = new SqlCommand(
                "SELECT TOP (@cantidad) c.IdCotizacion, c.FechaCotizacion, s.Nombre AS SucursalOrigen, " +
                "z.Provincia + ' - ' + z.Nombre AS ZonaDestino, t.Nombre AS Servicio, c.PesoTotalKg, " +
                "c.DistanciaKm, c.DuracionRutaMinutos, c.CostoCalculado, c.FechaEntregaEstimada, " +
                "u.NombreUsuario AS Usuario " +
                "FROM Cotizaciones c " +
                "INNER JOIN Sucursales s    ON s.IdSucursal = c.IdSucursalOrigen " +
                "INNER JOIN Zonas z         ON z.IdZona     = c.IdZonaDestino " +
                "INNER JOIN TiposServicio t ON t.IdServicio = c.IdServicio " +
                "INNER JOIN Usuarios u      ON u.IdUsuario  = c.IdUsuario " +
                "ORDER BY c.IdCotizacion DESC", conexion);
            cmd.Parameters.Add("@cantidad", SqlDbType.Int).Value = cantidad;

            using SqlDataReader lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(new CotizacionHistorialDto
                {
                    IdCotizacion = (int)lector["IdCotizacion"],
                    FechaCotizacion = (DateTime)lector["FechaCotizacion"],
                    SucursalOrigen = (string)lector["SucursalOrigen"],
                    ZonaDestino = (string)lector["ZonaDestino"],
                    Servicio = (string)lector["Servicio"],
                    PesoTotalKg = (decimal)lector["PesoTotalKg"],
                    DistanciaKm = lector["DistanciaKm"] as decimal?,
                    DuracionRutaMinutos = lector["DuracionRutaMinutos"] as int?,
                    CostoCalculado = (decimal)lector["CostoCalculado"],
                    FechaEntregaEstimada = (DateTime)lector["FechaEntregaEstimada"],
                    Usuario = (string)lector["Usuario"]
                });
            }
            return lista;
        }
    }
}
