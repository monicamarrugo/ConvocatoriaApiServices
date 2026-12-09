using Convocatoria.Application.StageResults;
using Microsoft.EntityFrameworkCore;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed partial class StagePublicationService
{
    public async Task<CorrectionEvaluationDto?> GetCorrectionEvaluationAsync(long claimId, CancellationToken cancellationToken)
    {
        var claim = await context.Reclamaciones.AsNoTracking()
            .Include(x => x.ConvocatoriaEtapa).Include(x => x.AutorizacionRectificacion)
            .Include(x => x.Rectificacion).SingleOrDefaultAsync(x => x.Id == claimId, cancellationToken);
        if (claim is null || !commissionScope.CanAccessRegistration(claim.CodigoInscripcion)
            || !ClaimResponseOutcomes.AllowsCorrection(claim.SentidoRespuesta)
            || claim.AutorizacionRectificacion?.Estado != ResultCorrectionAuthorizationStatuses.Authorized
            || claim.Rectificacion is not null) return null;
        var dto = new CorrectionEvaluationDto(claim.Id, claim.ConvocatoriaEtapa.CodigoTipoEtapa, claim.CodigoInscripcion);
        switch (dto.StageCode)
        {
            case StageCodes.MinimumRequirements:
                var minimum = await minimumEvaluations.GetMinimumRequirementsAsync(dto.RegistrationCode, cancellationToken);
                return minimum is null ? null : dto with { Minimum = minimum };
            case StageCodes.ResumeEvaluation:
                var resume = await resumeEvaluations.GetEvaluationAsync(dto.RegistrationCode, cancellationToken);
                return resume?.Evaluated != true ? null : dto with { Resume = resume };
            case StageCodes.AcademicCompetencies:
                var academic = await academicEvaluations.GetWorkspaceAsync(dto.RegistrationCode,
                    commissionScope.HasGlobalScope ? null : commissionScope.CurrentCommissionId, cancellationToken);
                return academic?.Consolidation?.Current != true ? null : dto with { Academic = academic };
            default: return null;
        }
    }

    private async Task<CorrectionEvaluationDto?> CalculateCorrectedAsync(CorrectionEvaluationDto original,
        CorrectionEvaluationValues values, string observation, CancellationToken ct)
    {
        var locked = new StageAvailabilityDto(false, default, default, "Evaluación rectificada por reclamación.");
        if (original.Minimum is { } minimum)
        {
            var submitted = values.Requirements;
            if (submitted is null || minimum.Requirements.Count == 0 || submitted.Count != minimum.Requirements.Count
                || submitted.Select(x => x.DocumentCode).Distinct().Count() != submitted.Count) return null;
            var items = new List<MinimumRequirementItemDto>();
            foreach (var item in minimum.Requirements)
            {
                var value = submitted.SingleOrDefault(x => x.DocumentCode == item.DocumentCode);
                if (value is null || !MinimumRequirementOutcomes.IsValid(value.Outcome)
                    || (value.Outcome == MinimumRequirementOutcomes.NotApplicable && !item.AllowsNotApplicable)
                    || value.Observation?.Length > 2000) return null;
                items.Add(item with { Outcome = value.Outcome, Observation = value.Observation?.Trim() });
            }
            var decision = items.All(x => x.Outcome is MinimumRequirementOutcomes.Meets or MinimumRequirementOutcomes.NotApplicable)
                ? StageDecisions.Admitted : StageDecisions.NotAdmitted;
            return original with { Minimum = minimum with { Requirements = items, Decision = decision,
                Justification = observation, Act = null, Availability = locked } };
        }
        if (original.Resume is { } resume)
        {
            if (values.Selections is null) return null;
            var calculated = await resumeEvaluations.CalculateCorrectionAsync(resume, values.Selections, observation, ct);
            return calculated is null ? null : original with { Resume = calculated with { Availability = locked } };
        }
        if (original.Academic is { Consolidation: { } consolidated } academic)
        {
            var scores = values.AcademicScores;
            if (scores is null || academic.Rubric.Items.Sum(x => x.Weight) != 100 || scores.Count != academic.Rubric.Items.Count
                || scores.Select(x => x.ItemCode).Distinct().Count() != scores.Count) return null;
            var items = new List<AcademicCompetencyConsolidatedItemDto>();
            foreach (var item in academic.Rubric.Items)
            {
                var value = scores.SingleOrDefault(x => x.ItemCode == item.Code);
                if (value is null || value.Score < item.Levels.Min(x => x.Value)
                    || value.Score > item.Levels.Max(x => x.Value)
                    || decimal.Round(value.Score, 4) != value.Score) return null;
                items.Add(new(item.Code, item.Name, value.Score,
                    decimal.Round(value.Score * item.Weight / 100m, 4, MidpointRounding.AwayFromZero)));
            }
            var total = items.Sum(x => x.AverageWeightedScore);
            var corrected = consolidated with { Items = items, TotalScore = total,
                Decision = total >= academic.Rubric.MinimumScore ? StageDecisions.Admitted : StageDecisions.NotAdmitted,
                ConsolidatedAt = DateTimeOffset.UtcNow, Act = null, Current = true };
            return original with { Academic = academic with { Consolidation = corrected, Availability = locked } };
        }
        return null;
    }
}
