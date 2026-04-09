using FluentValidation;

namespace DigitalHub.Application.Users;

public sealed class GetUserByIdQueryValidator : AbstractValidator<GetUserByIdQuery>
{
    public GetUserByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}
