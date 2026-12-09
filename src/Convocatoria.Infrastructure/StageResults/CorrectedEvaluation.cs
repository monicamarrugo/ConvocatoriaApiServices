using System.Text.Json;
using Convocatoria.Application.StageResults;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;

namespace Convocatoria.Infrastructure.StageResults;

internal static class CorrectedEvaluation
{
    public static async Task<CorrectionEvaluationDto?> LoadAsync(ApplicationDbContext context,
        string code, string stageCode, CancellationToken ct, bool publishedOnly = false)
    {
        var json = await context.RectificacionesResultadoEtapa.AsNoTracking()
            .Where(x => x.ResultadoEtapa.CodigoInscripcion == code
                && x.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa == stageCode
                && (!publishedOnly || x.ResultadoEtapa.ConvocatoriaEtapa.ResultadosPosterioresPublicados))
            .Select(x => x.EvaluacionCorregidaJson).SingleOrDefaultAsync(ct);
        return json is null ? null : JsonSerializer.Deserialize<CorrectionEvaluationDto>(json);
    }
}
