namespace Convocatoria.Application.Abstractions;

public interface IPublicResultsTokenService
{
    (string Token, DateTimeOffset ExpiresAt) Create(string registrationCode);
    string? Validate(string token);
}
