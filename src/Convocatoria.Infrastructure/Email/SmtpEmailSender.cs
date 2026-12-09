using System.Net;
using System.Net.Mail;
using Convocatoria.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;

namespace Convocatoria.Infrastructure.Email;

internal sealed class SmtpEmailSender(
    IOptions<SmtpOptions> options,
    ILogger<SmtpEmailSender> logger,
    ApplicationDbContext dbContext) : IEmailSender
{
    private readonly SmtpOptions _options = options.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("SMTP deshabilitado. No se envió {Subject} a {Recipient}.", message.Subject, message.To);
            return;
        }

        var audit = new CorreoEnvio
        {
            CodigoInscripcion = message.RegistrationCode,
            TipoCorreo = message.Type,
            Destinatario = message.To,
            Asunto = message.Subject,
            FechaIntento = DateTimeOffset.UtcNow,
            Estado = "PENDIENTE"
        };

        try
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(_options.FromAddress, _options.FromName),
                Subject = message.Subject,
                Body = message.HtmlBody,
                IsBodyHtml = true
            };
            mail.To.Add(new MailAddress(message.To));
            if (!string.IsNullOrWhiteSpace(_options.ReplyToAddress))
            {
                mail.ReplyToList.Add(new MailAddress(_options.ReplyToAddress));
            }
            if (!string.IsNullOrWhiteSpace(message.TextBody))
            {
                mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.TextBody, null, "text/plain"));
            }

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_options.UserName, _options.Password)
            };
            cancellationToken.ThrowIfCancellationRequested();
            await client.SendMailAsync(mail, cancellationToken);
            audit.Estado = "ENVIADO";
            audit.FechaEnvio = DateTimeOffset.UtcNow;
            logger.LogInformation("Correo {Subject} enviado por SMTP a {Recipient}.", message.Subject, message.To);
        }
        catch (Exception ex)
        {
            audit.Estado = "FALLIDO";
            audit.DetalleError = ex.Message.Length <= 2000 ? ex.Message : ex.Message[..2000];
            await SaveAuditAsync(audit);
            throw;
        }

        await SaveAuditAsync(audit);
    }

    private async Task SaveAuditAsync(CorreoEnvio audit)
    {
        try
        {
            dbContext.CorreosEnvio.Add(audit);
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo guardar la trazabilidad del correo {Subject} para {Recipient}.", audit.Asunto, audit.Destinatario);
        }
    }
}
