using Convocatoria.Application.StageResults;

namespace Convocatoria.Application.Abstractions;

public interface IResumeEvaluationService
{
    Task<ResumeEvaluationDto?> CalculateCorrectionAsync(ResumeEvaluationDto original, IReadOnlyCollection<ResumeSelectionValue> selections, string observation, CancellationToken cancellationToken);
    Task<ResumeEvaluationDashboardDto?> GetDashboardAsync(
        int callCode,
        string? profileCode,
        int? commissionId,
        CancellationToken cancellationToken);

    Task<ResumeEvaluationDto?> GetEvaluationAsync(
        string registrationCode,
        CancellationToken cancellationToken);

    Task<StageOperationResult> SaveEvaluationAsync(
        SaveResumeEvaluationCommand command,
        CancellationToken cancellationToken);

    Task<StageFileDownload?> GenerateEvaluationPdfAsync(
        string registrationCode,
        CancellationToken cancellationToken,
        bool includeSignatures = true, bool publishedOnly = false);

    Task<StageOperationResult> UploadSignedActAsync(
        UploadResumeEvaluationActCommand command,
        CancellationToken cancellationToken);

    Task<StageFileDownload?> GetSignedActAsync(
        string registrationCode,
        CancellationToken cancellationToken);
}
