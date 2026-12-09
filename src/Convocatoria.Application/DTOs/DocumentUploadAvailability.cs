namespace Convocatoria.Application.Documents;

public sealed record DocumentUploadAvailability(
    bool RegistrationExists,
    bool IsFinalized,
    bool IsCallOpen)
{
    public bool CanModify => RegistrationExists && !IsFinalized && IsCallOpen;

    public string? BlockingReason => !RegistrationExists
        ? "No se encontró la inscripción."
        : IsFinalized
            ? "La inscripción fue finalizada y sus documentos ya no pueden modificarse."
            : !IsCallOpen
                ? "El periodo de carga de documentos no se encuentra habilitado."
                : null;
}
