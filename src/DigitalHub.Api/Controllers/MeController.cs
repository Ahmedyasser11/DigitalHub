using DigitalHub.Application.Enrollments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DigitalHub.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/me")]
public sealed class MeController(IMediator mediator) : ControllerBase
{
    [HttpGet("enrollments")]
    [ProducesResponseType(typeof(ApiEnvelope<IReadOnlyList<MyEnrollmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MyEnrollments(CancellationToken cancellationToken)
    {
        var items = await mediator.Send(new GetMyEnrollmentsQuery(), cancellationToken);
        return Ok(Envelope.Ok(items));
    }
}
