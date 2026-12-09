namespace Convocatoria.Infrastructure.StageResults;

public sealed class StageDocumentOptions
{
    public const string SectionName = "StageDocuments";

    public string ResultActsDirectory { get; set; } = string.Empty;
    public string PublishedResultsDirectory { get; set; } = string.Empty;
    public string ClaimResponsesDirectory { get; set; } = string.Empty;
    public string ConsolidatedActsDirectory { get; set; } = string.Empty;
    public string InstitutionalLogoPath { get; set; } = string.Empty;
    public long MaxActSizeBytes { get; set; } = 10 * 1024 * 1024;
    public long MaxPublicDocumentSizeBytes { get; set; } = 20 * 1024 * 1024;
    public long MaxConsolidatedActSizeBytes { get; set; } = 100 * 1024 * 1024;
}
