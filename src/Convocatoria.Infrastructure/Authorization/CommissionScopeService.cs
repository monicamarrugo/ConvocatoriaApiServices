using System.Globalization;
using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Security;
using ConvocatoriaServices.Context.Application;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Convocatoria.Infrastructure.Authorization;

internal sealed class CommissionScopeService(
    IHttpContextAccessor httpContextAccessor,
    ApplicationDbContext dbContext) : ICommissionScopeService
{
    private System.Security.Claims.ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public bool HasGlobalScope =>
        User?.IsInRole(RoleNames.Administrador) == true
        || User?.IsInRole(RoleNames.ComiteCentral) == true;

    public int? CurrentCommissionId
    {
        get
        {
            var value = User?.FindFirst(SecurityClaimNames.CommissionId)?.Value;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var commissionId)
                ? commissionId
                : null;
        }
    }

    public bool CommissionExists(int commissionId) =>
        dbContext.Comision_Convocatorias.AsNoTracking().Any(item => item.id == commissionId);

    public bool CanAccessCommission(int commissionId) =>
        HasGlobalScope || IsEvaluatorForCommission(commissionId);

    public bool CanAccessProfile(string profileCode)
    {
        if (HasGlobalScope)
        {
            return true;
        }

        var commissionId = EvaluatorCommissionId();
        return commissionId.HasValue
            && !string.IsNullOrWhiteSpace(profileCode)
            && dbContext.FacultadPerfil.AsNoTracking().Any(item =>
                item.id_comision == commissionId.Value && item.perfil == profileCode.Trim());
    }

    public bool CanAccessRegistration(string registrationCode)
    {
        if (HasGlobalScope)
        {
            return true;
        }

        var commissionId = EvaluatorCommissionId();
        if (!commissionId.HasValue || string.IsNullOrWhiteSpace(registrationCode))
        {
            return false;
        }

        var normalizedCode = registrationCode.Trim().ToUpperInvariant();
        return dbContext.Inscripcion_Convocatorias
            .AsNoTracking()
            .Any(registration =>
                registration.codigo == normalizedCode
                && dbContext.FacultadPerfil.Any(profile =>
                    profile.id_comision == commissionId.Value
                    && profile.perfil == registration.codigo_perfil));
    }

    public bool CanAccessRegistrations(IEnumerable<string> registrationCodes)
    {
        var codes = registrationCodes
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return codes.Length > 0 && codes.All(CanAccessRegistration);
    }

    private bool IsEvaluatorForCommission(int commissionId) =>
        User?.IsInRole(RoleNames.Evaluador) == true && CurrentCommissionId == commissionId;

    private int? EvaluatorCommissionId() =>
        User?.IsInRole(RoleNames.Evaluador) == true ? CurrentCommissionId : null;
}
