namespace Convocatoria.Application.Documents;

public sealed class FinalizacionInscripcionResult
{
    public bool Succeeded { get; init; }
    public bool AlreadyFinalized { get; init; }
    public string? ErrorMessage { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public IReadOnlyCollection<string> UploadedDocumentTypes { get; init; } = Array.Empty<string>();
    public IReadOnlyCollection<string> MissingRequiredDocumentTypes { get; init; } = Array.Empty<string>();
}
