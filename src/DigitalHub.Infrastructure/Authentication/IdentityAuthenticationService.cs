using DigitalHub.Application.Abstractions;
using DigitalHub.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace DigitalHub.Infrastructure.Authentication;

public sealed class IdentityAuthenticationService(UserManager<ApplicationUser> userManager)
    : IIdentityAuthenticationService
{
    public async Task<IdentityLoginResult?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
            return null;

        if (!await userManager.CheckPasswordAsync(user, password))
            return null;

        var roles = await userManager.GetRolesAsync(user);
        return new IdentityLoginResult(
            user.Id,
            user.Email ?? email,
            user.FullName,
            roles.ToList());
    }
}
