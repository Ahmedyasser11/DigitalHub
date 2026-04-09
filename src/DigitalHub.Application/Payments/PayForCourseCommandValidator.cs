using FluentValidation;

namespace DigitalHub.Application.Payments;

public sealed class PayForCourseCommandValidator : AbstractValidator<PayForCourseCommand>
{
    public PayForCourseCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.Reference).MaximumLength(500).When(x => x.Reference is not null);
    }
}
