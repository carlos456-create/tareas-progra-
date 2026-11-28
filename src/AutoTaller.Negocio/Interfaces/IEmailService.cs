namespace AutoTaller.Negocio.Interfaces;

/// <summary>
/// Contrato para enviar correos. La capa de negocio solo conoce esta interfaz;
/// la implementación real (SMTP) está en AutoTaller.Infraestructura.
/// </summary>
public interface IEmailService
{
    Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default);
}
