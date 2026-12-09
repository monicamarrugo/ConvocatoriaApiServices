namespace Convocatoria.Application.Abstractions;

public interface ICommissionScopeService
{
    bool HasGlobalScope { get; }
    int? CurrentCommissionId { get; }
    bool CommissionExists(int commissionId);
    bool CanAccessCommission(int commissionId);
    bool CanAccessProfile(string profileCode);
    bool CanAccessRegistration(string registrationCode);
    bool CanAccessRegistrations(IEnumerable<string> registrationCodes);
}
