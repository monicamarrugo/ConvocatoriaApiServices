namespace Convocatoria.Application.Abstractions;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public sealed record EmailMessage(
    string RegistrationCode,
    string Type,
    string To,
    string Subject,
    string HtmlBody,
    string? TextBody = null);
