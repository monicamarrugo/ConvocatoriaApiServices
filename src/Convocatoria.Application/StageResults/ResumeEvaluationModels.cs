namespace Convocatoria.Application.StageResults;

public static class ResumeSelectionModes
{
    public const string Independent = "INDEPENDIENTE";
    public const string Repeatable = "REPETIBLE";
    public const string SingleChoice = "SELECCION_UNICA";
}

public static class ResumeCriterionFieldTypes
{
    public const string Text = "TEXTO";
    public const string List = "LISTA";
}

public sealed record ResumeProfileDto(string Code, string Name);

public sealed record ResumeApplicantDto(
    string RegistrationCode,
    string Identification,
    string FirstNames,
    string LastNames,
    string ProfileCode,
    string ProfileName,
    bool Evaluated,
    decimal? TotalScore,
    string? Decision);

public sealed record ResumeEvaluationDashboardDto(
    int CallCode,
    string CallName,
    string? SelectedProfileCode,
    StageAvailabilityDto Availability,
    IReadOnlyCollection<ResumeProfileDto> Profiles,
    IReadOnlyCollection<ResumeApplicantDto> Applicants);

public sealed record ResumeCriterionDto(
    string Code,
    string Name,
    int Order,
    decimal ProductScore,
    IReadOnlyCollection<ResumeCriterionFieldDto> Fields);

public sealed record ResumeCriterionFieldDto(
    string Code,
    string Label,
    string Type,
    bool Required,
    int Order,
    string? HelpText,
    bool ReplacesProductName,
    IReadOnlyCollection<ResumeCriterionFieldOptionDto> Options);

public sealed record ResumeCriterionFieldOptionDto(
    string Code,
    string Name,
    int Order);

public sealed record ResumeCategoryDto(
    string Code,
    string Name,
    int Order,
    decimal CategoryMaximum,
    string SelectionMode,
    int MaximumProducts,
    bool RequiresProductName,
    IReadOnlyCollection<ResumeCriterionDto> Criteria);

public sealed record ResumeAspectDto(
    string Code,
    string Name,
    int Order,
    decimal MaximumScore,
    IReadOnlyCollection<ResumeCategoryDto> Categories);

public sealed record ResumeRubricDto(
    string Code,
    string Name,
    int Version,
    decimal MinimumScore,
    IReadOnlyCollection<ResumeAspectDto> Aspects);

public sealed record ResumeSelectionDto(
    string CategoryCode,
    string CriterionCode,
    int ProductNumber,
    string? ProductName,
    decimal AssignedScore,
    IReadOnlyCollection<ResumeSelectionFieldValueDto> FieldValues);

public sealed record ResumeSelectionFieldValueDto(
    string FieldCode,
    string Value,
    string DisplayText);

public sealed record ResumeCategoryTotalDto(
    string CategoryCode,
    decimal Score);

public sealed record ResumeAspectTotalDto(
    string AspectCode,
    decimal Score);

public sealed record ResumeEvaluationDto(
    int CallCode,
    string CallName,
    string RegistrationCode,
    string Identification,
    string ApplicantName,
    string Faculty,
    string Program,
    string ProfileCode,
    bool Evaluated,
    ResumeRubricDto Rubric,
    IReadOnlyCollection<ResumeSelectionDto> Selections,
    IReadOnlyCollection<ResumeCategoryTotalDto> CategoryTotals,
    IReadOnlyCollection<ResumeAspectTotalDto> AspectTotals,
    decimal TotalScore,
    string? Decision,
    string GeneralObservation,
    StageActDto? Act,
    StageAvailabilityDto Availability);

public sealed record ResumeSelectionValue(
    string CategoryCode,
    string CriterionCode,
    int ProductNumber,
    string? ProductName,
    IReadOnlyCollection<ResumeSelectionFieldValue>? FieldValues);

public sealed record ResumeSelectionFieldValue(
    string FieldCode,
    string? Value);

public sealed record SaveResumeEvaluationCommand(
    int CallCode,
    string RegistrationCode,
    IReadOnlyCollection<ResumeSelectionValue> Selections,
    string GeneralObservation,
    Guid EvaluatorUserId);

public sealed record UploadResumeEvaluationActCommand(
    string RegistrationCode,
    StageActUpload Act,
    Guid UploaderUserId);
