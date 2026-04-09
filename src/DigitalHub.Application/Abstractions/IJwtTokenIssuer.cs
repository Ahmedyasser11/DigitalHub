namespace DigitalHub.Application.Abstractions;

public interface IJwtTokenIssuer
{
    string CreateAccessToken(Guid userId, string email, string fullName, IReadOnlyList<string> roles);
}
