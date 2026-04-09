using DigitalHub.Application.Common;
using DigitalHub.Application.Enrollments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DigitalHub.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/enrollments")]
public sealed class EnrollmentsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<EnrollResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Enroll([FromBody] EnrollRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new EnrollInCourseCommand(request.UserId, request.CourseId), cancellationToken);

        if (!result.Succeeded)
            return HttpResponses.FromFailure(result.Error!, result.Kind);

        return Ok(Envelope.Ok(new EnrollResponse(result.EnrollmentId!.Value)));
    }

    [HttpDelete("{userId:guid}/{courseId:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unenroll(Guid userId, Guid courseId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RemoveEnrollmentCommand(userId, courseId), cancellationToken);
        return HttpResponses.FromMutation(result);
    }
}

public sealed record EnrollRequest(Guid UserId, Guid CourseId);
public sealed record EnrollResponse(Guid EnrollmentId);
