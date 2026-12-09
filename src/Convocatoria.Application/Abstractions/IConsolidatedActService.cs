using Convocatoria.Application.StageResults;

namespace Convocatoria.Application.Abstractions;

public interface IConsolidatedActService
{
    Task<string?> GetDefinitiveBlockedReasonAsync(long stageId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ConsolidatedActCallDto>> GetCallsAsync(CancellationToken cancellationToken);
    Task<ConsolidatedActDashboardDto?> GetDashboardAsync(int callCode, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<string, PublicFinalResultDto>> GetFinalResultsAsync(int callCode, CancellationToken cancellationToken);
    Task<StageFileDownload?> GetIndividualActAsync(long actId, CancellationToken cancellationToken);
    Task<StageFileDownload?> GenerateAsync(long stageId, Guid userId, CancellationToken cancellationToken, bool definitive = false);
    Task<StageOperationResult> UploadSignedAsync(
        long stageId,
        PdfUpload document,
        Guid userId,
        CancellationToken cancellationToken, bool definitive = false);
    Task<StageFileDownload?> GetSignedAsync(long stageId, CancellationToken cancellationToken, bool definitive = false);
}
