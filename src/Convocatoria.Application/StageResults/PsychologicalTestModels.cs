namespace Convocatoria.Application.StageResults;

public sealed record PsychologicalProfileDto(
    string Code,
    string Name);

public sealed record PsychologicalApplicantDto(
    string RegistrationCode,
    string Identification,
    string FirstNames,
    string LastNames,
    string ProfileCode,
    string ProfileName,
    string? Decision,
    StageActDto? Report = null);

public sealed record PsychologicalTestDashboardDto(
    int CallCode,
    string CallName,
    string? SelectedProfileCode,
    StageAvailabilityDto Availability,
    IReadOnlyCollection<PsychologicalProfileDto> Profiles,
    IReadOnlyCollection<PsychologicalApplicantDto> Applicants);

public sealed record PsychologicalResultValue(
    string RegistrationCode,
    string Decision);

public sealed record SavePsychologicalResultsCommand(
    int CallCode,
    IReadOnlyCollection<PsychologicalResultValue> Results,
    Guid EvaluatorUserId);
