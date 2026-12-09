namespace Convocatoria.Application.StageResults;

public sealed record ApplicantReportDto(
    int Total,
    int Finalized,
    IReadOnlyList<ApplicantReportProfileDto> Profiles,
    IReadOnlyList<ApplicantReportStageDto> Stages,
    int FilteredTotal,
    int Page,
    int PageSize,
    IReadOnlyList<ApplicantReportRowDto> Rows);

public sealed record ApplicantReportProfileDto(string Code, string Name, int Total, int Finalized);
public sealed record ApplicantReportStageDto(string Code, string Name);
public sealed record ApplicantReportRowDto(
    string RegistrationCode, string ApplicantName, string ProfileCode, bool Finalized,
    IReadOnlyList<string> StageStatuses);
