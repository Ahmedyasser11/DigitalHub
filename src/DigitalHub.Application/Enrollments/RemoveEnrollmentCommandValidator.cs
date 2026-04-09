using FluentValidation;

namespace DigitalHub.Application.Enrollments;

public sealed class RemoveEnrollmentCommandValidator : AbstractValidator<RemoveEnrollmentCommand>
{
    public RemoveEnrollmentCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
    }
}
