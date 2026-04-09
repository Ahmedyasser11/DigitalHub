using DigitalHub.Application.Common;
using DigitalHub.Application.Payments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DigitalHub.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiEnvelope<Guid>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Pay([FromBody] PayForCourseRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new PayForCourseCommand(request.UserId, request.CourseId, request.Reference),
            cancellationToken);

        if (!result.Succeeded)
            return HttpResponses.FromFailure(result.Error!, result.Kind);

        return Ok(Envelope.Ok(result.Value!));
    }
}

public sealed record PayForCourseRequest(Guid UserId, Guid CourseId, string? Reference = null);
