using DigitalHub.Application.Abstractions;
using DigitalHub.Application.Common;
using MediatR;
using Microsoft.Extensions.Options;

namespace DigitalHub.Application.Auth;

public sealed record LoginCommand(string Email, string Password) : IRequest<MutationResult<LoginResponseDto>>;

public sealed record LoginResponseDto(
    string AccessToken,
    int ExpiresInSeconds,
    string TokenType,
    Guid UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);

public sealed class LoginCommandHandler(
    IIdentityAuthenticationService auth,
    IJwtTokenIssuer jwt,
    IOptions<JwtOptions> jwtOptions)
    : IRequestHandler<LoginCommand, MutationResult<LoginResponseDto>>
{
    public async Task<MutationResult<LoginResponseDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var login = await auth.AuthenticateAsync(request.Email.Trim(), request.Password, cancellationToken);
        if (login is null)
            return MutationResult<LoginResponseDto>.Fail(AppErrors.InvalidCredentials, FailureKind.Unauthorized);

        var token = jwt.CreateAccessToken(login.UserId, login.Email, login.FullName, login.Roles);
        var expiresSeconds = (int)TimeSpan.FromMinutes(jwtOptions.Value.ExpiresMinutes).TotalSeconds;

        return MutationResult<LoginResponseDto>.Ok(new LoginResponseDto(
            token,
            expiresSeconds,
            "Bearer",
            login.UserId,
            login.Email,
            login.FullName,
            login.Roles));
    }
}
