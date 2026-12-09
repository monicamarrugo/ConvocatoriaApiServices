namespace Convocatoria.Application.StageResults;

public sealed record CorrectionEvaluationDto(
    long ClaimId, string StageCode, string RegistrationCode,
    MinimumRequirementsEvaluationDto? Minimum = null,
    ResumeEvaluationDto? Resume = null,
    AcademicCompetencyWorkspaceDto? Academic = null);

public sealed record AcademicCorrectionValue(string ItemCode, decimal Score);
public sealed record CorrectionEvaluationValues(
    IReadOnlyCollection<MinimumRequirementValue>? Requirements = null,
    IReadOnlyCollection<ResumeSelectionValue>? Selections = null,
    IReadOnlyCollection<AcademicCorrectionValue>? AcademicScores = null);
