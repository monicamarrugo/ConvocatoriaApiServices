namespace Convocatoria.Application.StageResults;

public static class StageCodes
{
    public const string MinimumRequirements = "REQUISITOS_MINIMOS";
    public const string PsychologicalTest = "PRUEBA_PSICOLOGICA";
    public const string ResumeEvaluation = "HOJA_VIDA";
    public const string AcademicCompetencies = "COMPETENCIAS_ACADEMICAS";
    public const string FinalResults = "RESULTADOS_FINALES";

    public static readonly IReadOnlyCollection<string> CompetitionStages =
    [
        MinimumRequirements,
        PsychologicalTest,
        ResumeEvaluation,
        AcademicCompetencies
    ];
}

public static class StageDecisions
{
    public const string Admitted = "ADMITIDO";
    public const string NotAdmitted = "NO_ADMITIDO";
}

public static class MinimumRequirementOutcomes
{
    public const string Meets = "CUMPLE";
    public const string DoesNotMeet = "NO_CUMPLE";
    public const string NotApplicable = "NO_APLICA";

    public static bool IsValid(string? value) =>
        value is Meets or DoesNotMeet or NotApplicable;
}

public sealed record MinimumRequirementItemDto(
    string DocumentCode,
    string DocumentName,
    int Order,
    string? Outcome,
    bool AllowsNotApplicable,
    string? Observation);

public sealed record StageAvailabilityDto(
    bool CanWrite,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Message);

public sealed record StageActDto(
    string FileName,
    string ContentType,
    long Size,
    DateTimeOffset UploadedAt);

public sealed record MinimumRequirementsEvaluationDto(
    string RegistrationCode,
    IReadOnlyCollection<MinimumRequirementItemDto> Requirements,
    string? Decision,
    string? Justification,
    StageActDto? Act,
    StageAvailabilityDto Availability);

public sealed record MinimumRequirementValue(
    string DocumentCode,
    string? Outcome,
    string? Observation);

public sealed record StageActUpload(
    string FileName,
    string ContentType,
    long Size,
    Stream Content);

public sealed record SaveMinimumRequirementsCommand(
    string RegistrationCode,
    string Decision,
    string Justification,
    IReadOnlyCollection<MinimumRequirementValue> Requirements,
    Guid EvaluatorUserId);

public sealed record UploadMinimumRequirementsActCommand(
    string RegistrationCode,
    StageActUpload Act,
    Guid UploaderUserId);

public sealed record StageFileDownload(
    Stream Content,
    string ContentType,
    string FileName);

public sealed record StageOperationResult(bool Succeeded, string Message)
{
    public static StageOperationResult Success(string message) => new(true, message);
    public static StageOperationResult Failure(string message) => new(false, message);
}
