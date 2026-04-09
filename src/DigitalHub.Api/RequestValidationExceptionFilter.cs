using DigitalHub.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DigitalHub.Api;

internal sealed class RequestValidationExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not RequestValidationException ex)
            return;

        context.Result = new BadRequestObjectResult(Envelope.ValidationFailed(ex.Errors));
        context.ExceptionHandled = true;
    }
}
