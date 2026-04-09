using System.Security.Claims;
using DigitalHub.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace DigitalHub.Api;

public sealed class CurrentUserService(IHttpContextAccessor http) : ICurrentUserService
{
    public Guid? UserId
    {
        get
        {
            var v = http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(v, out var id) ? id : null;
        }
    }

    public bool IsAuthenticated => http.HttpContext?.User.Identity?.IsAuthenticated == true;

    public bool IsInRole(string role) => http.HttpContext?.User.IsInRole(role) ?? false;
}
