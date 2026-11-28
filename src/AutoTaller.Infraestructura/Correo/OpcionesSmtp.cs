namespace AutoTaller.Infraestructura.Correo;

/// <summary>
/// Configuración SMTP. Host/puerto pueden ir en appsettings; Usuario y Contrasena
/// SOLO en User Secrets o variables de entorno (nunca en el repositorio).
/// </summary>
public class OpcionesSmtp
{
    public const string Seccion = "Smtp";

    public string Host { get; set; } = string.Empty;
    public int Puerto { get; set; } = 587;
    /// <summary>
    /// "StartTls" (puerto 587, recomendado), "Ssl" (puerto 465) o
    /// "Ninguna" (solo permitido con Host = localhost, para servidores SMTP de prueba locales).
    /// </summary>
    public string Seguridad { get; set; } = "StartTls";
    public string Usuario { get; set; } = string.Empty;
    public string Contrasena { get; set; } = string.Empty;
    public string RemitenteCorreo { get; set; } = string.Empty;
    public string RemitenteNombre { get; set; } = "AutoTaller";
}
