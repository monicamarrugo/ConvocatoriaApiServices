using Convocatoria.Application.StageResults;

namespace Convocatoria.Application.Abstractions;

public interface IStagePublicationService
{
    Task<StageOperationResult> UpdateAfterClaimsAsync(long stageId, bool published, PdfUpload? document, Guid userId, CancellationToken cancellationToken);
    Task<CorrectionEvaluationDto?> GetCorrectionEvaluationAsync(long claimId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<CallOptionDto>> GetCallsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<StagePublicationDto>> GetStagesAsync(int callCode, CancellationToken cancellationToken);
    Task<StageOperationResult> UpdateStageAsync(UpdateStagePublicationCommand command, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<PublishedStageDocumentDto>> GetPublishedDocumentsAsync(CancellationToken cancellationToken);
    Task<StageFileDownload?> GetPublishedDocumentAsync(long documentId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ManagedClaimDto>> GetClaimsAsync(
        long stageId,
        string? profileCode,
        CancellationToken cancellationToken);
    Task<StageFileDownload?> GetClaimResponseAsync(long claimId, CancellationToken cancellationToken);
    Task<StageFileDownload?> GetClaimAttachmentAsync(long claimId, CancellationToken cancellationToken);
    Task<StageOperationResult> UploadClaimResponseAsync(
        long claimId,
        PdfUpload response,
        string responseOutcome,
        string responseObservation,
        Guid userId,
        CancellationToken cancellationToken);
    Task<StageOperationResult> AuthorizeResultCorrectionAsync(
        long claimId,
        Guid userId,
        CancellationToken cancellationToken);
    Task<StageOperationResult> SetClaimResponseDecisionAsync(
        long claimId,
        string responseOutcome,
        string responseObservation,
        Guid userId,
        CancellationToken cancellationToken);
    Task<StageOperationResult> CorrectClaimResultAsync(
        CorrectClaimResultCommand command,
        CancellationToken cancellationToken);
}
