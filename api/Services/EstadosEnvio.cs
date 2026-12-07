namespace EnviosExpress.API.Services
{
    /// <summary>
    /// Reglas de estados del envío (las mismas de frmSeguimiento en el Proyecto #1).
    /// Ahora también se validan en el servidor: aunque alguien llame a la API
    /// directamente, no podrá saltarse una transición.
    /// </summary>
    public static class EstadosEnvio
    {
        public const string Registrado = "Registrado";
        public const string EnTransito = "En tránsito";
        public const string EnSucursalDestino = "En sucursal destino";
        public const string EnReparto = "En reparto";
        public const string Entregado = "Entregado";
        public const string IntentoFallido = "Intento fallido";
        public const string Devuelto = "Devuelto";
        public const string Cancelado = "Cancelado";

        public static readonly string[] Todos =
        {
            Registrado, EnTransito, EnSucursalDestino, EnReparto, Entregado, IntentoFallido, Devuelto, Cancelado
        };

        /// <summary>Estados a los que se puede pasar desde el estado actual.</summary>
        public static List<string> Siguientes(string estadoActual)
        {
            switch (estadoActual)
            {
                case Registrado:
                    return new List<string> { EnTransito, EnSucursalDestino, EnReparto };
                case EnTransito:
                    return new List<string> { EnSucursalDestino };
                case EnSucursalDestino:
                    return new List<string> { EnReparto };
                case EnReparto:
                    return new List<string> { Entregado, IntentoFallido };
                case IntentoFallido:
                    return new List<string> { EnReparto, Devuelto };
                default:
                    return new List<string>();   // Entregado, Devuelto y Cancelado son finales
            }
        }

        public static bool EsFinal(string estado)
        {
            return estado == Entregado || estado == Devuelto || estado == Cancelado;
        }

        /// <summary>
        /// Sucursal donde ocurre el movimiento (misma lógica que usaba frmSeguimiento):
        /// en tránsito no hay sucursal; al devolver vuelve a la de origen; el resto ocurre en la de destino.
        /// </summary>
        public static int? SucursalDelMovimiento(string estadoNuevo, int idSucursalOrigen, int idSucursalDestino)
        {
            switch (estadoNuevo)
            {
                case EnSucursalDestino:
                case EnReparto:
                case Entregado:
                case IntentoFallido:
                    return idSucursalDestino;
                case Devuelto:
                    return idSucursalOrigen;
                default:
                    return null;
            }
        }
    }
}
