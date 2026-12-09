using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Security;

namespace Convocatoria.Application.Users;

public sealed class UserManagementService(
    IUserRepository users,
    IPasswordService passwords,
    ICommissionScopeService commissionScope)
{
    public async Task<CreateUserResult> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var normalizedUserName = request.UserName.Trim().ToUpperInvariant();
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        if (await users.UserNameOrEmailExistsAsync(normalizedUserName, normalizedEmail, cancellationToken))
        {
            return CreateUserResult.Failure("El nombre de usuario o correo ya está registrado.");
        }

        var requestedRoles = request.Roles
            .Select(role => role.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (requestedRoles.Any(role => !RoleNames.All.Contains(role)))
        {
            return CreateUserResult.Failure("Uno o más roles no son válidos.");
        }

        var isEvaluator = requestedRoles.Contains(RoleNames.Evaluador);
        var hasGlobalRole = requestedRoles.Contains(RoleNames.Administrador)
            || requestedRoles.Contains(RoleNames.ComiteCentral);
        if (isEvaluator && !hasGlobalRole && !request.CommissionId.HasValue)
        {
            return CreateUserResult.Failure("Los usuarios evaluadores deben estar asociados a una comisión.");
        }

        if (!isEvaluator && request.CommissionId.HasValue)
        {
            return CreateUserResult.Failure("Solo los usuarios con rol EVALUADOR pueden asociarse a una comisión.");
        }

        if (request.CommissionId.HasValue && !commissionScope.CommissionExists(request.CommissionId.Value))
        {
            return CreateUserResult.Failure("La comisión seleccionada no existe.");
        }

        var roles = new List<Role>();
        foreach (var roleName in requestedRoles)
        {
            var role = await users.FindRoleByNameAsync(roleName, cancellationToken);
            if (role is null)
            {
                return CreateUserResult.Failure($"El rol {roleName} aún no existe en la base de datos.");
            }

            roles.Add(role);
        }

        var user = new User(request.UserName, request.Email, "PENDING_HASH");
        user.ChangePassword(passwords.Hash(user, request.Password));
        user.LinkToCommission(request.CommissionId);
        user.LinkToParticipant(request.ParticipantIdentification);

        foreach (var role in roles)
        {
            user.AssignRole(role);
        }

        if (request.MustChangePassword)
        {
            user.RequirePasswordChange();
        }

        await users.AddAsync(user, cancellationToken);
        await users.SaveChangesAsync(cancellationToken);
        return CreateUserResult.Success(UserSummary.From(user));
    }

    public async Task<IReadOnlyCollection<UserSummary>> ListAsync(CancellationToken cancellationToken) =>
        (await users.ListAsync(cancellationToken)).Select(UserSummary.From).ToArray();

    public async Task<bool> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return false;
        }

        if (active)
        {
            user.Activate();
        }
        else
        {
            user.Deactivate();
            user.RevokeAllRefreshTokens();
        }

        await users.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<CreateUserResult> SetCommissionAsync(
        Guid id,
        int? commissionId,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return CreateUserResult.Failure("El usuario no existe.");
        }

        var roles = user.UserRoles.Select(userRole => userRole.Role.Name).ToArray();
        var isEvaluator = roles.Contains(RoleNames.Evaluador);
        var hasGlobalRole = roles.Contains(RoleNames.Administrador) || roles.Contains(RoleNames.ComiteCentral);
        if (isEvaluator && !hasGlobalRole && !commissionId.HasValue)
        {
            return CreateUserResult.Failure("Los usuarios evaluadores deben estar asociados a una comisión.");
        }

        if (!isEvaluator && commissionId.HasValue)
        {
            return CreateUserResult.Failure("Solo los usuarios con rol EVALUADOR pueden asociarse a una comisión.");
        }

        if (commissionId.HasValue && !commissionScope.CommissionExists(commissionId.Value))
        {
            return CreateUserResult.Failure("La comisión seleccionada no existe.");
        }

        user.LinkToCommission(commissionId);
        user.RevokeAllRefreshTokens();
        await users.SaveChangesAsync(cancellationToken);
        return CreateUserResult.Success(UserSummary.From(user));
    }
}
