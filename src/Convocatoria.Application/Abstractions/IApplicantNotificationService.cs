namespace Convocatoria.Application.Abstractions;

public interface IApplicantNotificationService
{
    Task RegistrationCreatedAsync(string email, string fullName, string registrationCode, string callName, int callYear, CancellationToken cancellationToken = default);
    Task DocumentUploadSessionClosedAsync(
        string email,
        string fullName,
        string registrationCode,
        string callName,
        int callYear,
        IReadOnlyCollection<string> sessionDocumentTypes,
        IReadOnlyCollection<string> allUploadedDocumentTypes,
        CancellationToken cancellationToken = default);
    Task RegistrationFinalizedAsync(
        string email,
        string fullName,
        string registrationCode,
        string callName,
        int callYear,
        IReadOnlyCollection<string> uploadedDocumentTypes,
        CancellationToken cancellationToken = default);
}
