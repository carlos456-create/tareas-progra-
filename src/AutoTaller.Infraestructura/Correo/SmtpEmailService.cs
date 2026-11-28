using AutoTaller.Negocio.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AutoTaller.Infraestructura.Correo;

/// <summary>
/// Implementación real de IEmailService: envía el mensaje a través de un servidor SMTP
/// (por ejemplo Gmail con contraseña de aplicación, Outlook, Brevo, Mailtrap Sending, etc.).
/// </summary>
public class SmtpEmailService : IEmailService
{
    private readonly OpcionesSmtp _opciones;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IOptions<OpcionesSmtp> opciones, ILogger<SmtpEmailService> logger)
    {
        _opciones = opciones.Value;
        _logger = logger;
    }

    public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_opciones.Host) || string.IsNullOrWhiteSpace(_opciones.Usuario))
            throw new InvalidOperationException("El servicio SMTP no está configurado. Revise la sección 'Smtp' en User Secrets.");

        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(_opciones.RemitenteNombre,
            string.IsNullOrWhiteSpace(_opciones.RemitenteCorreo) ? _opciones.Usuario : _opciones.RemitenteCorreo));
        mensaje.To.Add(MailboxAddress.Parse(destinatario));
        mensaje.Subject = asunto;
        mensaje.Body = new BodyBuilder { HtmlBody = cuerpoHtml }.ToMessageBody();

        using var cliente = new SmtpClient();
        var seguridad = ObtenerSeguridad();

        await cliente.ConnectAsync(_opciones.Host, _opciones.Puerto, seguridad, ct);
        await cliente.AuthenticateAsync(_opciones.Usuario, _opciones.Contrasena, ct);
        await cliente.SendAsync(new SendRequest(mensaje), ct);
        await cliente.DisconnectAsync(true, ct);

        _logger.LogInformation("Correo enviado mediante {Host} con asunto '{Asunto}'", _opciones.Host, asunto);
    }

    private SecureSocketOptions ObtenerSeguridad()
    {
        switch (_opciones.Seguridad.Trim().ToLowerInvariant())
        {
            case "starttls": return SecureSocketOptions.StartTls;
            case "ssl": return SecureSocketOptions.SslOnConnect;
            case "ninguna":
                // Sin cifrado las credenciales viajarían en claro: solo se acepta en la propia máquina.
                if (_opciones.Host is "localhost" or "127.0.0.1")
                    return SecureSocketOptions.None;
                throw new InvalidOperationException("Smtp:Seguridad = Ninguna solo se permite con Host = localhost.");
            default:
                throw new InvalidOperationException($"Valor no válido para Smtp:Seguridad: '{_opciones.Seguridad}'. Use StartTls, Ssl o Ninguna.");
        }
    }
}
