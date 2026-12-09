namespace Convocatoria.Application.StageResults;

public sealed record AcademicCompetencyProfileDto(string Code, string Name);

public sealed record AcademicCompetencyApplicantDto(
    string RegistrationCode,
    string Identification,
    string FirstNames,
    string LastNames,
    string ProfileCode,
    string ProfileName,
    int EvaluationCount,
    bool Consolidated,
    bool ConsolidationCurrent,
    decimal? TotalScore,
    string? Decision);

public sealed record AcademicCompetencyDashboardDto(
    int CallCode,
    string CallName,
    string? SelectedProfileCode,
    StageAvailabilityDto Availability,
    IReadOnlyCollection<AcademicCompetencyProfileDto> Profiles,
    IReadOnlyCollection<AcademicCompetencyApplicantDto> Applicants);

public sealed record AcademicCompetencyLevelDto(
    string Code,
    string Name,
    int Value,
    string Description);

public sealed record AcademicCompetencyItemDto(
    long Id,
    string Code,
    string Name,
    string Description,
    string Type,
    int Order,
    decimal Weight,
    IReadOnlyCollection<AcademicCompetencyLevelDto> Levels);

public sealed record AcademicCompetencyRubricDto(
    long Id,
    string Code,
    string Name,
    int Version,
    decimal MinimumScore,
    IReadOnlyCollection<AcademicCompetencyItemDto> Items);

public sealed record AcademicEvaluatorSummaryDto(
    int EvaluationId,
    string Identification,
    string Name,
    decimal TotalScore,
    string Decision,
    string Observation,
    StageActDto? Act,
    DateTimeOffset UpdatedAt);

public sealed record AcademicCompetencyWorkspaceDto(
    int CallCode,
    string CallName,
    string RegistrationCode,
    string Identification,
    string ApplicantName,
    string Faculty,
    string Program,
    string ProfileCode,
    AcademicCompetencyRubricDto Rubric,
    IReadOnlyCollection<AcademicEvaluatorSummaryDto> Evaluations,
    AcademicCompetencyConsolidationDto? Consolidation,
    StageAvailabilityDto Availability);

public sealed record AcademicCompetencySelectionDto(
    string ItemCode,
    string LevelCode,
    decimal Score,
    decimal WeightedScore);

public sealed record AcademicCompetencyEvaluationDto(
    int EvaluationId,
    string EvaluatorIdentification,
    string EvaluatorName,
    string Observation,
    IReadOnlyCollection<AcademicCompetencySelectionDto> Selections,
    decimal TotalScore,
    string Decision,
    StageActDto? Act,
    DateTimeOffset UpdatedAt);

public sealed record AcademicCompetencySelectionValue(string ItemCode, string LevelCode);

public sealed record SaveAcademicCompetencyEvaluationCommand(
    string RegistrationCode,
    string EvaluatorIdentification,
    string EvaluatorName,
    string Observation,
    IReadOnlyCollection<AcademicCompetencySelectionValue> Selections,
    Guid UserId);

public sealed record UploadAcademicCompetencyActCommand(
    string RegistrationCode,
    int EvaluationId,
    StageActUpload Act,
    Guid UploaderUserId);

public sealed record AcademicCompetencyConsolidatedItemDto(
    string ItemCode,
    string ItemName,
    decimal AverageScore,
    decimal AverageWeightedScore);

public sealed record AcademicCompetencyConsolidationDto(
    decimal TotalScore,
    string Decision,
    int EvaluatorCount,
    bool Current,
    IReadOnlyCollection<AcademicCompetencyConsolidatedItemDto> Items,
    DateTimeOffset ConsolidatedAt,
    StageActDto? Act);
