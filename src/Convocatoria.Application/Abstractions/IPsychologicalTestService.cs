using Convocatoria.Application.StageResults;

namespace Convocatoria.Application.Abstractions;

public interface IPsychologicalTestService
{
    Task<StageOperationResult> UploadIndividualReportAsync(string registrationCode, PdfUpload report, Guid userId, CancellationToken cancellationToken);
    Task<StageFileDownload?> GetIndividualReportAsync(string registrationCode, CancellationToken cancellationToken);
    Task<PsychologicalTestDashboardDto?> GetDashboardAsync(
        int callCode,
        string? profileCode,
        CancellationToken cancellationToken);

    Task<StageOperationResult> SaveResultsAsync(
        SavePsychologicalResultsCommand command,
        CancellationToken cancellationToken);

    Task<StageFileDownload?> GenerateReportAsync(
        int callCode,
        string? profileCode,
        CancellationToken cancellationToken);
}
