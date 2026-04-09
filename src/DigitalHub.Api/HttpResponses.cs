using DigitalHub.Application.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DigitalHub.Api;

internal static class HttpResponses
{
    public static IActionResult FromMutation(MutationResult result)
    {
        if (result.Succeeded)
            return new OkObjectResult(Envelope.OkEmpty());

        return FromFailure(result.Error, result.Kind);
    }

    public static IActionResult FromFailure(string? error, FailureKind kind) =>
        kind switch
        {
            FailureKind.NotFound => new NotFoundObjectResult(Envelope.Fail(error ?? "Not found.")),
            FailureKind.Conflict => new ConflictObjectResult(Envelope.Fail(error ?? "Conflict.")),
            FailureKind.Unauthorized => new UnauthorizedObjectResult(Envelope.Fail(error ?? "Unauthorized.")),
            FailureKind.Forbidden => new ObjectResult(Envelope.Fail(error ?? "Forbidden.")) { StatusCode = StatusCodes.Status403Forbidden },
            _ => new BadRequestObjectResult(Envelope.Fail(error ?? "Bad request."))
        };
}
