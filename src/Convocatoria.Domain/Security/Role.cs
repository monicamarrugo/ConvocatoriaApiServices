namespace Convocatoria.Domain.Security;

public sealed class Role
{
    private readonly List<UserRole> _userRoles = [];

    private Role()
    {
    }

    public Role(string name, string? description = null)
    {
        Id = Guid.NewGuid();
        Name = name.Trim().ToUpperInvariant();
        Description = description?.Trim();

        if (!RoleNames.All.Contains(Name))
        {
            throw new ArgumentOutOfRangeException(nameof(name), name, "El rol no está soportado.");
        }
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles;
}
