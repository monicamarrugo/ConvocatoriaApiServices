namespace Convocatoria.Application.StageResults;

public sealed record ConsolidatedActCallDto(
    int Code,
    string Name,
    DateOnly? StartDate,
    DateOnly? EndDate);

public sealed record IndividualStageActDto(
    long ResultId,
    long? ActId,
    int CommissionId,
    string CommissionName,
    string Faculty,
    string Program,
    string ProfileCode,
    string RegistrationCode,
    string ApplicantName,
    string Identification,
    string Decision,
    decimal? Score,
    bool HasSignedAct,
    string? ActFileName,
    DateTimeOffset? ActUploadedAt,
    decimal? ResumeScore = null,
    decimal? AcademicScore = null,
    decimal? ResumeWeightedScore = null,
    decimal? AcademicWeightedScore = null,
    string? PendingReason = null,
    string? PsychologicalReportFileName = null,
    bool EnteredByClaim = false);

public sealed record ConsolidatedActVersionDto(
    long Id,
    int Version,
    string GeneratedFileName,
    int ResultCount,
    int PendingCount,
    DateTimeOffset GeneratedAt,
    bool HasSignedDocument,
    string? SignedFileName,
    DateTimeOffset? SignedUploadedAt,
    bool RequiresRegeneration);

public sealed record ConsolidatedActStageDto(
    long StageId,
    string StageCode,
    string StageName,
    int Order,
    bool FormatAvailable,
    string? FormatAvailabilityMessage,
    int ApplicableCount,
    int ResultCount,
    int PendingCount,
    ConsolidatedActVersionDto? LatestVersion,
    IReadOnlyCollection<IndividualStageActDto> IndividualActs,
    bool DefinitiveAvailable = false,
    string? DefinitiveBlockedReason = null,
    ConsolidatedActVersionDto? DefinitiveVersion = null);

public sealed record ConsolidatedActDashboardDto(
    int CallCode,
    string CallName,
    IReadOnlyCollection<ConsolidatedActStageDto> Stages);
