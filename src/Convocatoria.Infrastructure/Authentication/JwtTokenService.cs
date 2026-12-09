using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.Authentication;
using Convocatoria.Domain.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Convocatoria.Infrastructure.Authentication;

internal sealed class JwtTokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public TokenResult Create(User user, IReadOnlyCollection<string> roles)
    {
        var now = DateTimeOffset.UtcNow;
        var accessTokenExpiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.UserName),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new(SecurityClaimNames.MustChangePassword, user.MustChangePassword.ToString().ToLowerInvariant(), ClaimValueTypes.Boolean)
        };

        claims.AddRange(roles.Select(role => new Claim(SecurityClaimNames.Role, role)));
        if (user.CommissionId.HasValue)
        {
            claims.Add(new Claim(
                SecurityClaimNames.CommissionId,
                user.CommissionId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer32));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            Expires = accessTokenExpiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        var handler = new JwtSecurityTokenHandler();
        var accessToken = handler.WriteToken(handler.CreateToken(descriptor));
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var refreshTokenExpiresAt = now.AddDays(_options.RefreshTokenDays);
        user.AddRefreshToken(new RefreshToken(user.Id, RefreshToken.Hash(refreshToken), refreshTokenExpiresAt));

        var authenticatedUser = new AuthenticatedUser(
            user.Id,
            user.UserName,
            user.Email,
            roles,
            user.MustChangePassword,
            user.CommissionId,
            user.ParticipantIdentification);

        return new TokenResult(
            accessToken,
            accessTokenExpiresAt,
            refreshToken,
            refreshTokenExpiresAt,
            authenticatedUser);
    }
}
