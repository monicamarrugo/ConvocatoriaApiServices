namespace Convocatoria.Infrastructure.StageResults;

internal sealed record FinalResultScore(decimal? ResumeContribution, decimal? AcademicContribution,
    decimal? Total, string Decision);

internal static class FinalResultsCalculation
{
    public const decimal ResumeWeight = 0.60m;
    public const decimal AcademicWeight = 0.40m;
    public const decimal MinimumScore = 70m;

    public static FinalResultScore Calculate(decimal? resumeScore, decimal? academicScore)
    {
        decimal? resume = resumeScore.HasValue ? Math.Round(resumeScore.Value * ResumeWeight, 4, MidpointRounding.AwayFromZero) : null;
        decimal? academic = academicScore.HasValue ? Math.Round(academicScore.Value * AcademicWeight, 4, MidpointRounding.AwayFromZero) : null;
        decimal? total = resume + academic;
        return new(resume, academic, total, !total.HasValue ? "PENDIENTE"
            : resumeScore >= MinimumScore && academicScore >= MinimumScore ? "ELEGIBLE" : "NO_ELEGIBLE");
    }
}
