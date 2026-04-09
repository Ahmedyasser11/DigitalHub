using DigitalHub.Application.Auditing;
using DigitalHub.Application.Abstractions;
using DigitalHub.Application.Common;
using DigitalHub.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Payments;

public sealed record PayForCourseCommand(Guid UserId, Guid CourseId, string? Reference = null)
    : IRequest<MutationResult<Guid>>;

public sealed class PayForCourseCommandHandler(
    IApplicationDbContext db,
    IAuditEventPublisher auditEvents,
    ICurrentUserService currentUser)
    : IRequestHandler<PayForCourseCommand, MutationResult<Guid>>
{
    public async Task<MutationResult<Guid>> Handle(PayForCourseCommand request, CancellationToken cancellationToken)
    {
        var mayPayForOthers = currentUser.IsInRole(AppRoles.Admin) || currentUser.IsInRole(AppRoles.StudentAffairs);
        if (!mayPayForOthers
            && currentUser.UserId is { } callerId
            && callerId != request.UserId)
            return MutationResult<Guid>.Fail(AppErrors.CannotPayForAnotherUser, FailureKind.Forbidden);

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);
        if (user is null)
            return MutationResult<Guid>.Fail(AppErrors.UserNotFound, FailureKind.NotFound);

        var course = await db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null)
            return MutationResult<Guid>.Fail(AppErrors.CourseNotFound, FailureKind.NotFound);

        var alreadyPaid = await db.Payments.AnyAsync(
            p => p.UserId == request.UserId && p.CourseId == request.CourseId,
            cancellationToken);
        if (alreadyPaid)
            return MutationResult<Guid>.Fail(AppErrors.AlreadyPaidForCourse, FailureKind.Conflict);

        if (course.Price < 0)
            return MutationResult<Guid>.Fail(AppErrors.CoursePriceInvalid);

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            CourseId = request.CourseId,
            Amount = course.Price,
            Currency = "USD",
            PaidAtUtc = DateTime.UtcNow,
            Reference = string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim()
        };

        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);

        var meta = AuditJson.Serialize(new
        {
            eventType = "CoursePaymentCompleted",
            paymentId = payment.Id,
            userId = user.Id,
            userEmail = user.Email,
            userFullName = user.FullName,
            courseId = course.Id,
            courseTitle = course.Title,
            amount = payment.Amount,
            currency = payment.Currency,
            paidAtUtc = payment.PaidAtUtc,
            reference = payment.Reference,
            coursePriceAtPurchase = course.Price
        });

        await auditEvents.PublishAsync(
            new AuditEvent(
                request.UserId,
                AuditActions.PayCourse,
                nameof(Payment),
                payment.Id,
                DateTime.UtcNow,
                meta),
            cancellationToken);

        return MutationResult<Guid>.Ok(payment.Id);
    }
}
