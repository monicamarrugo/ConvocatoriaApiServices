using Convocatoria.Application.StageResults;
using Microsoft.EntityFrameworkCore;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed partial class StageResultService
{
    public async Task<ApplicantReportDto?> GetApplicantReportAsync(
        int callCode, string? profileCode, int? commissionId, int page, CancellationToken cancellationToken)
    {
        const int pageSize = 50;
        if (!await context.Convocatorias.AnyAsync(call => call.codigo == callCode, cancellationToken))
            return null;

        var registrations = context.Inscripcion_Convocatorias.AsNoTracking()
            .Where(item => item.codigo_convocatoria == callCode);
        if (commissionId.HasValue)
        {
            registrations = registrations.Where(item => context.FacultadPerfil.Any(profile =>
                profile.id_comision == commissionId.Value && profile.perfil == item.codigo_perfil));
        }
        var totalsByProfile = registrations.GroupBy(item => item.codigo_perfil)
            .Select(group => new { Code = group.Key, Total = group.Count(), Finalized = group.Sum(item => item.finalizada ? 1 : 0) });
        var profiles = await (
            from counts in totalsByProfile
            join profile in context.Perfiles.AsNoTracking() on counts.Code equals profile.codigo into matchingProfiles
            from profile in matchingProfiles.DefaultIfEmpty()
            orderby counts.Code
            select new ApplicantReportProfileDto(counts.Code, profile == null ? counts.Code : profile.nombre,
                counts.Total, counts.Finalized)
        ).ToArrayAsync(cancellationToken);
        var total = profiles.Sum(profile => profile.Total);
        var selectedProfile = string.IsNullOrWhiteSpace(profileCode) ? null : profileCode.Trim();
        if (selectedProfile is not null)
            registrations = registrations.Where(item => item.codigo_perfil == selectedProfile);
        var filteredTotal = selectedProfile is null ? total : await registrations.CountAsync(cancellationToken);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, (filteredTotal - 1) / pageSize + 1));

        var stages = await context.ConvocatoriasEtapa.AsNoTracking()
            .Where(item => item.CodigoConvocatoria == callCode &&
                (StageCodes.CompetitionStages.Contains(item.CodigoTipoEtapa) || item.CodigoTipoEtapa == StageCodes.FinalResults))
            .OrderBy(item => item.Orden).ThenBy(item => item.Id)
            .Select(item => new ApplicantReportStageDto(item.CodigoTipoEtapa, item.TipoEtapa.Nombre))
            .ToArrayAsync(cancellationToken);

        var entries = await (
            from registration in registrations
            join participant in context.Participantes.AsNoTracking()
                on registration.identificacion_participante equals participant.identificacion into matchingParticipants
            from participant in matchingParticipants.DefaultIfEmpty()
            orderby registration.codigo_perfil, participant.apellidos, participant.nombres, registration.codigo
            select new
            {
                Code = registration.codigo,
                Name = participant == null ? null : participant.nombres + " " + participant.apellidos,
                ProfileCode = registration.codigo_perfil,
                Finalized = registration.finalizada
            }
        ).Skip((currentPage - 1) * pageSize).Take(pageSize).ToArrayAsync(cancellationToken);

        var codes = entries.Select(item => item.Code).ToArray();
        var results = await context.ResultadosEtapa.AsNoTracking()
            .Where(item => codes.Contains(item.CodigoInscripcion)
                && item.ConvocatoriaEtapa.CodigoConvocatoria == callCode
                && StageCodes.CompetitionStages.Contains(item.ConvocatoriaEtapa.CodigoTipoEtapa)
                && (item.ConvocatoriaEtapa.CodigoTipoEtapa != StageCodes.AcademicCompetencies ||
                    context.Evaluacion_Competencia_Consolidado.Any(consolidated =>
                        consolidated.codigo_inscripcion == item.CodigoInscripcion && consolidated.vigente)))
            .Select(item => new
            {
                item.CodigoInscripcion,
                StageCode = item.ConvocatoriaEtapa.CodigoTipoEtapa,
                Decision = item.Rectificacion != null ? item.Rectificacion.DecisionNueva : item.Decision,
                Score = item.Rectificacion != null ? item.Rectificacion.PuntajeNuevo : item.Puntaje
            })
            .ToArrayAsync(cancellationToken);

        var byRegistration = results.ToLookup(item => item.CodigoInscripcion, StringComparer.OrdinalIgnoreCase);
        var rows = entries.Select(entry =>
        {
            var decisions = byRegistration[entry.Code].ToDictionary(item => item.StageCode, item => (item.Decision, item.Score));
            return new ApplicantReportRowDto(entry.Code, entry.Name?.Trim() ?? "", entry.ProfileCode, entry.Finalized,
                stages.Select(stage => ResolveReportStatus(stage.Code, entry.Finalized, decisions)).ToArray());
        }).ToArray();
        return new ApplicantReportDto(total, profiles.Sum(profile => profile.Finalized), profiles, stages,
            filteredTotal, currentPage, pageSize, rows);
    }

    private static string ResolveReportStatus(
        string stage, bool finalized, IReadOnlyDictionary<string, (string? Decision, decimal? Score)> results)
    {
        var result = results.GetValueOrDefault(stage);
        if (result.Decision is StageDecisions.Admitted or StageDecisions.NotAdmitted)
            return result.Decision;
        if (!finalized) return "INSCRIPCION_SIN_FINALIZAR";

        if (stage == StageCodes.FinalResults)
        {
            var resume = results.GetValueOrDefault(StageCodes.ResumeEvaluation);
            var academic = results.GetValueOrDefault(StageCodes.AcademicCompetencies);
            if (resume.Score.HasValue && academic.Score.HasValue)
                return FinalResultsCalculation.Calculate(resume.Score, academic.Score).Decision;
            return results.Values.Any(item => item.Decision == StageDecisions.NotAdmitted)
                ? "NO_APLICA" : "PENDIENTE";
        }

        var prerequisite = stage switch
        {
            StageCodes.PsychologicalTest => StageCodes.MinimumRequirements,
            StageCodes.ResumeEvaluation => StageCodes.PsychologicalTest,
            StageCodes.AcademicCompetencies => StageCodes.ResumeEvaluation,
            _ => null
        };
        if (prerequisite is null) return "PENDIENTE";
        return ResolveReportStatus(prerequisite, true, results) switch
        {
            StageDecisions.NotAdmitted or "NO_APLICA" => "NO_APLICA",
            StageDecisions.Admitted => "PENDIENTE",
            _ => "AUN_NO_HABILITADA"
        };
    }
}
