namespace Convocatoria.Domain.Security;

public sealed class User
{
    private readonly List<UserRole> _userRoles = [];
    private readonly List<RefreshToken> _refreshTokens = [];

    private User()
    {
    }

    public User(string userName, string email, string passwordHash)
    {
        Id = Guid.NewGuid();
        UserName = NormalizeRequired(userName, nameof(userName));
        NormalizedUserName = UserName.ToUpperInvariant();
        Email = NormalizeRequired(email, nameof(email));
        NormalizedEmail = Email.ToUpperInvariant();
        PasswordHash = NormalizeRequired(passwordHash, nameof(passwordHash));
        IsActive = true;
        MustChangePassword = false;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public string NormalizedUserName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public bool MustChangePassword { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? LastLoginAtUtc { get; private set; }
    public int? CommissionId { get; private set; }
    public string? ParticipantIdentification { get; private set; }

    public IReadOnlyCollection<UserRole> UserRoles => _userRoles;
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens;

    public void RegisterSuccessfulLogin() => LastLoginAtUtc = DateTimeOffset.UtcNow;

    public void RequirePasswordChange() => MustChangePassword = true;

    public void ChangePassword(string passwordHash)
    {
        PasswordHash = NormalizeRequired(passwordHash, nameof(passwordHash));
        MustChangePassword = false;
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    public void LinkToCommission(int? commissionId) => CommissionId = commissionId;

    public void LinkToParticipant(string? identification) =>
        ParticipantIdentification = string.IsNullOrWhiteSpace(identification) ? null : identification.Trim();

    public void AssignRole(Role role)
    {
        ArgumentNullException.ThrowIfNull(role);
        if (_userRoles.All(userRole => userRole.RoleId != role.Id))
        {
            _userRoles.Add(new UserRole(Id, role));
        }
    }

    public void AddRefreshToken(RefreshToken refreshToken)
    {
        ArgumentNullException.ThrowIfNull(refreshToken);
        _refreshTokens.Add(refreshToken);
    }

    public void RevokeAllRefreshTokens()
    {
        foreach (var refreshToken in _refreshTokens.Where(token => token.IsActive(DateTimeOffset.UtcNow)))
        {
            refreshToken.Revoke();
        }
    }

    private static string NormalizeRequired(string value, string parameterName)
    {
        var normalized = value.Trim();
        return normalized.Length > 0
            ? normalized
            : throw new ArgumentException("El valor es obligatorio.", parameterName);
    }
}
