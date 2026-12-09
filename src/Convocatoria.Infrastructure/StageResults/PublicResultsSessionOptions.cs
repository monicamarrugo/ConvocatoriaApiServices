namespace Convocatoria.Infrastructure.StageResults;

public sealed class PublicResultsSessionOptions
{
    public const string SectionName = "PublicResults";
    public int SessionMinutes { get; set; } = 30;
}
