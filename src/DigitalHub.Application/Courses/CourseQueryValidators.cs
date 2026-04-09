using FluentValidation;

namespace DigitalHub.Application.Courses;

public sealed class GetCourseByIdQueryValidator : AbstractValidator<GetCourseByIdQuery>
{
    public GetCourseByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}
