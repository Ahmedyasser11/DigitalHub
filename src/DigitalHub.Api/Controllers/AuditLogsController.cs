using DigitalHub.Application.Audits;
using DigitalHub.Application.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DigitalHub.Api.Controllers;

[Authorize(Roles = AppRoles.Admin)]
[ApiController]
[Route("api/auditlogs")]
public sealed class AuditLogsController(IMediator mediator) : ControllerBase
{
    /// <summary>Lists audit logs. Tries Elasticsearch first when configured; falls back to SQL if ES is unavailable.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiEnvelope<IReadOnlyList<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int take = 50,
        [FromQuery] Guid? userId = null,
        [FromQuery] string? action = null,
        [FromQuery] string? entityName = null,
        [FromQuery] Guid? entityId = null,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var items = await mediator.Send(
            new GetAuditLogsQuery(take, userId, action, entityName, entityId, fromUtc, toUtc),
            cancellationToken);
        return Ok(Envelope.Ok(items));
    }
}
