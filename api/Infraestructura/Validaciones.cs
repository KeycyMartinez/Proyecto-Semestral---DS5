namespace EnviosExpress.API.Infraestructura
{
    /// <summary>Validaciones pequeñas que se usan en varios controladores.</summary>
    public static class Validaciones
    {
        /// <summary>
        /// Misma regla que frmClientes: el correo es opcional, pero si se escribe
        /// debe tener una @ y un punto después de ella.
        /// </summary>
        public static bool CorreoValido(string correo)
        {
            if (string.IsNullOrWhiteSpace(correo))
            {
                return true;
            }

            correo = correo.Trim();
            int arroba = correo.IndexOf('@');
            return arroba > 0
                   && correo.IndexOf('.', arroba) > arroba + 1
                   && !correo.EndsWith(".")
                   && !correo.Contains(' ');
        }

        /// <summary>
        /// Acepta "7", "000007", "ee-000007" o "EE-000007" y devuelve "EE-000007".
        /// </summary>
        public static string NormalizarGuia(string texto)
        {
            texto = (texto ?? "").Trim().ToUpperInvariant();

            if (int.TryParse(texto, out int numero))
            {
                return "EE-" + numero.ToString().PadLeft(6, '0');
            }
            if (texto.StartsWith("EE") && !texto.StartsWith("EE-") && int.TryParse(texto.Substring(2), out numero))
            {
                return "EE-" + numero.ToString().PadLeft(6, '0');
            }
            return texto;
        }
    }
}
