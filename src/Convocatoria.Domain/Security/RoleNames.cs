namespace Convocatoria.Domain.Security;

public static class RoleNames
{
    public const string Administrador = "ADMINISTRADOR";
    public const string ComiteCentral = "COMITE_CENTRAL";
    public const string Evaluador = "EVALUADOR";
    public const string Psicologia = "PSICOLOGIA";
    public const string Aspirante = "ASPIRANTE";

    public static readonly IReadOnlyCollection<string> All =
    [
        Administrador,
        ComiteCentral,
        Evaluador,
        Psicologia,
        Aspirante
    ];
}
