using System.IdentityModel.Tokens.Jwt;
using Convocatoria.Application.Users;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = RoleNames.Administrador, Policy = AuthorizationPolicyNames.PasswordChanged)]
public sealed class UsersController(UserManagementService users) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<UserSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<UserSummary>>> List(CancellationToken cancellationToken) =>
        Ok(await users.ListAsync(cancellationToken));

    [HttpPost]
    [ProducesResponseType<UserSummary>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserSummary>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await users.CreateAsync(request, cancellationToken);
        return result.Succeeded
            ? Created($"/api/users/{result.User!.Id}", result.User)
            : BadRequest(new { message = result.Error });
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(
        Guid id,
        [FromBody] SetUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        var subject = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!request.Active && Guid.TryParse(subject, out var currentUserId) && currentUserId == id)
        {
            return BadRequest(new { message = "No puede desactivar su propio usuario." });
        }

        return await users.SetActiveAsync(id, request.Active, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpPatch("{id:guid}/commission")]
    [ProducesResponseType<UserSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserSummary>> SetCommission(
        Guid id,
        [FromBody] SetUserCommissionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await users.SetCommissionAsync(id, request.CommissionId, cancellationToken);
        return result.Succeeded
            ? Ok(result.User)
            : BadRequest(new { message = result.Error });
    }
}

public sealed record SetUserStatusRequest(bool Active);
public sealed record SetUserCommissionRequest(int? CommissionId);
