using Convocatoria.Application.StageResults;

namespace Convocatoria.Application.Abstractions;

public interface IAcademicCompetencyService
{
    Task<AcademicCompetencyDashboardDto?> GetDashboardAsync(
        int callCode, string? profileCode, int? commissionId, CancellationToken cancellationToken);
    Task<AcademicCompetencyWorkspaceDto?> GetWorkspaceAsync(
        string registrationCode, int? commissionId, CancellationToken cancellationToken);
    Task<AcademicCompetencyEvaluationDto?> GetEvaluationAsync(
        string registrationCode, string evaluatorIdentification, CancellationToken cancellationToken);
    Task<StageOperationResult> SaveEvaluationAsync(
        SaveAcademicCompetencyEvaluationCommand command, CancellationToken cancellationToken);
    Task<StageOperationResult> ConsolidateAsync(
        string registrationCode, Guid userId, CancellationToken cancellationToken);
    Task<StageFileDownload?> GenerateConsolidatedPdfAsync(
        string registrationCode, CancellationToken cancellationToken);
    Task<StageOperationResult> UploadConsolidatedSignedActAsync(
        string registrationCode, StageActUpload act, Guid uploaderUserId, CancellationToken cancellationToken);
    Task<StageFileDownload?> GetConsolidatedSignedActAsync(
        string registrationCode, CancellationToken cancellationToken);
}
