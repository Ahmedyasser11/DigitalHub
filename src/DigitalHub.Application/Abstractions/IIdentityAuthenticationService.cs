namespace DigitalHub.Application.Abstractions;

public sealed record IdentityLoginResult(
    Guid UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);

public interface IIdentityAuthenticationService
{
    Task<IdentityLoginResult?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken);
}
