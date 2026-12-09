using System.Text.Json;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed partial class StagePublicationService
{
    public async Task<StageOperationResult> UpdateAfterClaimsAsync(long stageId, bool published,
        PdfUpload? document, Guid userId, CancellationToken cancellationToken)
    {
        if (!commissionScope.HasGlobalScope)
            return StageOperationResult.Failure("Sólo Comisión Central y Administrador pueden publicar resultados.");
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM convocatoria_etapa WHERE id = {stageId} FOR UPDATE", cancellationToken);
        var stage = await context.ConvocatoriasEtapa.Include(x => x.TipoEtapa)
            .SingleOrDefaultAsync(x => x.Id == stageId, cancellationToken);
        if (stage is null || !stage.TipoEtapa.PermiteReclamacion)
            return StageOperationResult.Failure("Esta etapa no permite publicar resultados después de reclamaciones.");
        if (published || document is not null)
        {
            var blocked = await consolidatedActs.GetDefinitiveBlockedReasonAsync(stageId, cancellationToken);
            if (blocked is not null) return StageOperationResult.Failure(blocked);
        }
        var current = await context.DocumentosPublicacionEtapa.SingleOrDefaultAsync(x =>
            x.ConvocatoriaEtapaId == stageId && x.Activo && x.EsPosteriorReclamaciones, cancellationToken);
        if (published && current is null && document is null)
            return StageOperationResult.Failure("Cargue el PDF de resultados después de reclamaciones antes de publicarlo.");
        if (published && current is not null && document is null
            && await context.RectificacionesResultadoEtapa.AnyAsync(x =>
                x.ResultadoEtapa.ConvocatoriaEtapaId == stageId && x.FechaRectificacion > current.FechaCarga, cancellationToken))
            return StageOperationResult.Failure("Hay correcciones posteriores al documento. Cargue una nueva versión antes de publicar.");

        ValidatedPdf? pdf = null;
        if (document is not null)
        {
            var validation = await PdfStorage.ValidateAsync(document, _options.MaxPublicDocumentSizeBytes, cancellationToken);
            if (validation.Pdf is null) return StageOperationResult.Failure(validation.Error!);
            pdf = validation.Pdf;
        }
        string? absolutePath = null;
        try
        {
            var now = DateTimeOffset.UtcNow;
            var wasPublished = stage.ResultadosPosterioresPublicados;
            if (pdf is not null)
            {
                var relative = Path.Combine(stage.CodigoConvocatoria.ToString(),
                    PdfStorage.SafeSegment(stage.CodigoTipoEtapa), "despues-reclamaciones", $"{Guid.NewGuid():N}.pdf");
                absolutePath = PdfStorage.ResolvePath(_options.PublishedResultsDirectory, relative,
                    nameof(StageDocumentOptions.PublishedResultsDirectory));
                Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
                await File.WriteAllBytesAsync(absolutePath, pdf.Bytes, cancellationToken);
                if (current is not null)
                {
                    current.Activo = false;
                    await context.SaveChangesAsync(cancellationToken);
                }
                var version = (await context.DocumentosPublicacionEtapa.Where(x => x.ConvocatoriaEtapaId == stageId)
                    .Select(x => (int?)x.Version).MaxAsync(cancellationToken) ?? 0) + 1;
                context.DocumentosPublicacionEtapa.Add(new DocumentoPublicacionEtapa {
                    ConvocatoriaEtapaId = stageId, EsPosteriorReclamaciones = true, Activo = true, Version = version,
                    NombreOriginal = pdf.OriginalName, NombreAlmacenado = Path.GetFileName(relative), RutaRelativa = relative,
                    TipoContenido = "application/pdf", Tamano = pdf.Bytes.LongLength, HashSha256 = pdf.HashSha256,
                    UsuarioCargaId = userId, FechaCarga = now
                });
            }
            stage.ResultadosPosterioresPublicados = published;
            if (!published) stage.FechaPublicacionPosteriores = null;
            else if (!wasPublished || pdf is not null) stage.FechaPublicacionPosteriores = now;
            context.AuditoriasPublicacionEtapa.Add(new AuditoriaPublicacionEtapa {
                ConvocatoriaEtapaId = stageId, Accion = "PUBLICACION_POST_RECLAMACIONES",
                Detalle = JsonSerializer.Serialize(new { Published = published, DocumentReplaced = pdf is not null }),
                UsuarioId = userId, Fecha = now
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return StageOperationResult.Success("La publicación después de reclamaciones fue guardada correctamente.");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            if (absolutePath is not null && File.Exists(absolutePath)) File.Delete(absolutePath);
            throw;
        }
    }
}
