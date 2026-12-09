namespace Convocatoria.Application.Abstractions;
public record MailRecoveryRow(long Id,string RegistrationCode,string Type,string Recipient,string Subject,DateTimeOffset AttemptedAt,string Status,string? Error,string? RecoveryStatus);
public record MailRecoveryPage(IReadOnlyList<MailRecoveryRow> Items,int Total,int Page);
public record MailRecoveryPreview(long Id,string? Recipient,string? Subject,string? TextBody,bool CanRetry,string? BlockedReason);
public record MailRecoveryResult(bool Succeeded,string Message,string Status);
public interface IMailRecoveryService
{
 Task<MailRecoveryPage> ListAsync(string? search,string? type,int page,CancellationToken ct);
 Task<MailRecoveryPreview> PreviewAsync(long id,CancellationToken ct);
 Task<MailRecoveryResult> RetryAsync(long id,Guid adminId,CancellationToken ct);
}
