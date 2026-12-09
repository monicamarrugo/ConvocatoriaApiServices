namespace Convocatoria.Application.Users;

public sealed record CreateUserResult(UserSummary? User, string? Error)
{
    public bool Succeeded => User is not null;
    public static CreateUserResult Success(UserSummary user) => new(user, null);
    public static CreateUserResult Failure(string error) => new(null, error);
}
