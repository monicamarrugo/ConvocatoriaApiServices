namespace Convocatoria.Application.StageResults;

public static class ClaimStatuses
{
    public const string Filed = "RADICADA";
    public const string UnderReview = "EN_ESTUDIO";
    public const string Answered = "RESPONDIDA";
}

public static class ClaimResponseOutcomes
{
    public const string Granted = "PROSPERA";
    public const string Denied = "NO_PROSPERA";
    public static bool IsValid(string outcome) =>
        outcome is Granted or Denied;

    public static bool AllowsCorrection(string? outcome) =>
        outcome is Granted;
}

public static class ResultCorrectionAuthorizationStatuses
{
    public const string Authorized = "AUTORIZADA";
    public const string Used = "UTILIZADA";
}

public sealed record PdfUpload(
    string FileName,
    string ContentType,
    long Size,
    Stream Content);

public sealed record CallOptionDto(
    int Code,
    string Name,
    DateOnly? StartDate,
    DateOnly? EndDate);

public sealed record StageDocumentDto(
    long Id,
    string FileName,
    long Size,
    int Version,
    DateTimeOffset UploadedAt);

public sealed record StagePublicationDto(
    long StageId,
    int CallCode,
    string StageCode,
    string StageName,
    int Order,
    bool ResultsPublished,
    DateTimeOffset? PublishedAt,
    bool AllowsClaims,
    bool ClaimsEnabled,
    DateTimeOffset? ClaimsStartAt,
    DateTimeOffset? ClaimsEndAt,
    StageDocumentDto? Document,
    bool ConsolidatedDocumentNeedsUpdate,
    bool AfterClaimsPublished = false,
    DateTimeOffset? AfterClaimsPublishedAt = null,
    StageDocumentDto? AfterClaimsDocument = null,
    string? AfterClaimsBlockedReason = null,
    bool AfterClaimsDocumentNeedsUpdate = false);

public sealed record UpdateStagePublicationCommand(
    long StageId,
    bool ResultsPublished,
    bool ClaimsEnabled,
    DateTimeOffset? ClaimsStartAt,
    DateTimeOffset? ClaimsEndAt,
    PdfUpload? ConsolidatedDocument,
    Guid UserId);

public sealed record PublishedStageDocumentDto(
    long DocumentId,
    int CallCode,
    string CallName,
    string StageName,
    DateTimeOffset PublishedAt,
    string FileName,
    long Size,
    long StageId = 0,
    bool AfterClaims = false,
    bool AllowsClaims = false);

public sealed record ApplicantResultSummaryDto(
    string RegistrationCode,
    string Name,
    string Identification,
    string ProfileCode,
    string ProfileName,
    int CallCode,
    string CallName);

public sealed record PublicClaimResponseDto(
    long ClaimId,
    string FilingNumber,
    string Status,
    string Argument,
    DateTimeOffset FiledAt,
    bool HasAttachment,
    string? AttachmentFileName,
    long? AttachmentSize,
    bool HasPublishedResponse,
    string? ResponseFileName,
    DateTimeOffset? RespondedAt,
    string? ResponseOutcome);

public sealed record PublicResumeCategoryScoreDto(
    string Code,
    string Name,
    int Order,
    decimal Score,
    decimal MaximumScore);

public sealed record PublicResumeAspectScoreDto(
    string Code,
    string Name,
    int Order,
    decimal Score,
    decimal MaximumScore,
    IReadOnlyCollection<PublicResumeCategoryScoreDto> Categories);

public sealed record PublicResumeScoreBreakdownDto(
    decimal OriginalTotalScore,
    IReadOnlyCollection<PublicResumeAspectScoreDto> Aspects);

public sealed record PublicMinimumRequirementDto(string Code, string Name, string? Outcome, string? Observation);

public sealed record PublicAcademicItemDto(
    string Code, string Name, string Type, decimal Weight, decimal AverageScore, decimal Contribution);

public sealed record PublicAcademicBreakdownDto(
    decimal OriginalTotalScore, IReadOnlyCollection<PublicAcademicItemDto> Items);

public sealed record PublicFinalResultDto(
    decimal ResumeScore, decimal AcademicScore, decimal ResumeWeight, decimal AcademicWeight,
    decimal ResumeContribution, decimal AcademicContribution, decimal Total, string Decision);

public sealed record PublicStageResultDto(
    long StageId,
    string StageCode,
    string StageName,
    int Order,
    bool Published,
    string Status,
    string? Decision,
    decimal? Score,
    string? Justification,
    DateTimeOffset? PublishedAt,
    string? ContinuationMessage,
    bool AllowsClaims,
    bool CanFileClaim,
    string? ClaimAvailabilityMessage,
    DateTimeOffset? ClaimsStartAt,
    DateTimeOffset? ClaimsEndAt,
    PublicClaimResponseDto? Claim,
    bool CorrectedByClaim,
    DateTimeOffset? CorrectedAt,
    PublicResumeScoreBreakdownDto? ResumeScoreBreakdown,
    IReadOnlyCollection<PublicMinimumRequirementDto>? MinimumRequirements = null,
    PublicAcademicBreakdownDto? AcademicBreakdown = null,
    PublicFinalResultDto? FinalResult = null);

public sealed record PublicResultsDashboardDto(
    ApplicantResultSummaryDto Applicant,
    IReadOnlyCollection<PublicStageResultDto> Stages);

public sealed record PublicResultsSessionDto(
    string SessionToken,
    DateTimeOffset ExpiresAt,
    PublicResultsDashboardDto Dashboard);

public sealed record CreateClaimCommand(
    string RegistrationCode,
    long StageId,
    string Argument,
    PdfUpload? Attachment);

public sealed record ManagedClaimDto(
    long ClaimId,
    string FilingNumber,
    long StageId,
    string RegistrationCode,
    string ApplicantName,
    string Identification,
    string ProfileCode,
    string Profile,
    string Argument,
    string Status,
    DateTimeOffset FiledAt,
    bool HasAttachment,
    string? AttachmentFileName,
    long? AttachmentSize,
    bool HasResponse,
    string? ResponseFileName,
    DateTimeOffset? RespondedAt,
    string? ResponseOutcome,
    string? ResponseObservation,
    string? CorrectionAuthorizationStatus,
    DateTimeOffset? CorrectionAuthorizedAt,
    bool HasCorrection,
    DateTimeOffset? CorrectedAt,
    string? CurrentDecision,
    decimal? CurrentScore,
    string? CurrentJustification,
    bool StageRequiresScore);

public sealed record CorrectClaimResultCommand(
    long ClaimId,
    string Decision,
    decimal? Score,
    string Observation,
    Guid UserId,
    CorrectionEvaluationValues? Evaluation = null);
