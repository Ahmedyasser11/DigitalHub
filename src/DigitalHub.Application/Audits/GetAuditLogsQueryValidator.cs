using FluentValidation;

namespace DigitalHub.Application.Audits;

public sealed class GetAuditLogsQueryValidator : AbstractValidator<GetAuditLogsQuery>
{
    public GetAuditLogsQueryValidator()
    {
        RuleFor(x => x.Take).InclusiveBetween(1, 500);
        RuleFor(x => x.Action!).MaximumLength(128).When(x => x.Action is not null);
        RuleFor(x => x.EntityName!).MaximumLength(200).When(x => x.EntityName is not null);
        RuleFor(x => x)
            .Must(x => !x.FromUtc.HasValue || !x.ToUtc.HasValue || x.ToUtc.Value >= x.FromUtc.Value)
            .WithMessage("toUtc must be greater than or equal to fromUtc.");
    }
}
