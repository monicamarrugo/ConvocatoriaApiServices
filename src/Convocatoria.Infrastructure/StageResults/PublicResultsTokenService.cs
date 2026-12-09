using System.Security.Cryptography;
using System.Text;
using Convocatoria.Application.Abstractions;
using Convocatoria.Infrastructure.Authentication;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed class PublicResultsTokenService(
    IOptions<JwtOptions> jwtOptions,
    IOptions<PublicResultsSessionOptions> sessionOptions) : IPublicResultsTokenService
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(jwtOptions.Value.SigningKey);
    private readonly int _sessionMinutes = sessionOptions.Value.SessionMinutes;

    public (string Token, DateTimeOffset ExpiresAt) Create(string registrationCode)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(_sessionMinutes);
        var payloadText = $"{expiresAt.ToUnixTimeSeconds()}|{registrationCode.Trim().ToUpperInvariant()}";
        var payload = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(payloadText));
        var signature = Sign(payload);
        return ($"{payload}.{signature}", expiresAt);
    }

    public string? Validate(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var parts = token.Split('.', 2);
        if (parts.Length != 2)
        {
            return null;
        }

        var expected = Sign(parts[0]);
        var suppliedBytes = Encoding.ASCII.GetBytes(parts[1]);
        var expectedBytes = Encoding.ASCII.GetBytes(expected);
        if (suppliedBytes.Length != expectedBytes.Length
            || !CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes))
        {
            return null;
        }

        try
        {
            var payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(parts[0]));
            var values = payload.Split('|', 2);
            if (values.Length != 2
                || !long.TryParse(values[0], out var expiresAt)
                || DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= expiresAt
                || string.IsNullOrWhiteSpace(values[1]))
            {
                return null;
            }

            return values[1];
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private string Sign(string payload)
    {
        using var hmac = new HMACSHA256(_key);
        return Base64UrlEncoder.Encode(hmac.ComputeHash(Encoding.UTF8.GetBytes($"public-results|{payload}")));
    }
}
