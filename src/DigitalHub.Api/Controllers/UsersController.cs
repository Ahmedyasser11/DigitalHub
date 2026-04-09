using System.Security.Claims;
using DigitalHub.Application.Common;
using DigitalHub.Application.Users;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DigitalHub.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/users")]
public sealed class UsersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<IReadOnlyList<UserListDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var items = await mediator.Send(new GetUsersQuery(), cancellationToken);
        return Ok(Envelope.Ok(items));
    }

    [HttpGet("{id:guid}", Name = "GetUserById")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs},{AppRoles.User}")]
    [ProducesResponseType(typeof(ApiEnvelope<UserDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        if (User.IsInRole(AppRoles.User))
        {
            var self = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(self, out var selfId) || selfId != id)
                return Forbid();
        }

        var user = await mediator.Send(new GetUserByIdQuery(id), cancellationToken);
        if (user is null)
            return NotFound(ApiEnvelope<UserDetailDto>.Fail("User not found."));

        return Ok(Envelope.Ok(user));
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<Guid>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new CreateUserCommand(request.Email, request.FullName, request.Password, request.Role),
            cancellationToken);
        if (!result.Succeeded)
            return HttpResponses.FromFailure(result.Error!, result.Kind);

        var location = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/api/users/{result.Value}";
        return Created(location, Envelope.Ok(result.Value));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateUserCommand(id, request.Email, request.FullName), cancellationToken);
        return HttpResponses.FromMutation(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteUserCommand(id), cancellationToken);
        return HttpResponses.FromMutation(result);
    }
}

public sealed record CreateUserRequest(string Email, string FullName, string Password, string Role);
public sealed record UpdateUserRequest(string Email, string FullName);
