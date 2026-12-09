using Convocatoria.Application.StageResults;

namespace Convocatoria.Application.Abstractions;

public interface IPublicResultsService
{
    Task<PublicResultsDashboardDto?> AuthenticateAsync(string registrationCode, string email, CancellationToken cancellationToken);
    Task<PublicResultsDashboardDto?> GetDashboardAsync(string registrationCode, CancellationToken cancellationToken);
    Task<StageOperationResult> CreateClaimAsync(CreateClaimCommand command, CancellationToken cancellationToken);
    Task<StageFileDownload?> GetClaimResponseAsync(
        string registrationCode,
        long claimId,
        CancellationToken cancellationToken);
    Task<StageFileDownload?> GetClaimAttachmentAsync(
        string registrationCode,
        long claimId,
        CancellationToken cancellationToken);
}
