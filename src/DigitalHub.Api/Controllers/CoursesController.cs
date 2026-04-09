using DigitalHub.Application.Common;
using DigitalHub.Application.Courses;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DigitalHub.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/courses")]
public sealed class CoursesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiEnvelope<IReadOnlyList<CourseListDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var items = await mediator.Send(new GetCoursesQuery(), cancellationToken);
        return Ok(Envelope.Ok(items));
    }

    [HttpGet("{id:guid}", Name = "GetCourseById")]
    [ProducesResponseType(typeof(ApiEnvelope<CourseDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var course = await mediator.Send(new GetCourseByIdQuery(id), cancellationToken);
        if (course is null)
            return NotFound(ApiEnvelope<CourseDetailDto>.Fail("Course not found."));

        return Ok(Envelope.Ok(course));
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<Guid>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCourseRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new CreateCourseCommand(request.Title, request.Price), cancellationToken);
        if (!result.Succeeded)
            return HttpResponses.FromFailure(result.Error!, result.Kind);

        var location = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/api/courses/{result.Value}";
        return Created(location, Envelope.Ok(result.Value));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCourseRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateCourseCommand(id, request.Title, request.Price), cancellationToken);
        return HttpResponses.FromMutation(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StudentAffairs}")]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiEnvelope<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteCourseCommand(id), cancellationToken);
        return HttpResponses.FromMutation(result);
    }
}

public sealed record CreateCourseRequest(string Title, decimal Price);
public sealed record UpdateCourseRequest(string Title, decimal Price);
