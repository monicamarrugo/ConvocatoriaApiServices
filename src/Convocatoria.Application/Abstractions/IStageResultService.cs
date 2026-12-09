using Convocatoria.Application.StageResults;

namespace Convocatoria.Application.Abstractions;

public interface IStageResultService
{
    Task<ApplicantReportDto?> GetApplicantReportAsync(int callCode, string? profileCode, int? commissionId, int page, CancellationToken cancellationToken);

    Task<MinimumRequirementsEvaluationDto?> GetMinimumRequirementsAsync(
        string registrationCode,
        CancellationToken cancellationToken);

    Task<StageOperationResult> SaveMinimumRequirementsAsync(
        SaveMinimumRequirementsCommand command,
        CancellationToken cancellationToken);

    Task<StageOperationResult> UploadMinimumRequirementsActAsync(
        UploadMinimumRequirementsActCommand command,
        CancellationToken cancellationToken);

    Task<StageFileDownload?> GenerateMinimumRequirementsActDraftAsync(
        string registrationCode,
        CancellationToken cancellationToken);

    Task<StageFileDownload?> GetMinimumRequirementsActAsync(
        string registrationCode,
        CancellationToken cancellationToken);
}
