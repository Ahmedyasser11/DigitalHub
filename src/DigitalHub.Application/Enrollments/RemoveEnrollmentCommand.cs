using DigitalHub.Application.Auditing;
using DigitalHub.Application.Abstractions;
using DigitalHub.Application.Common;
using DigitalHub.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Enrollments;

public sealed record RemoveEnrollmentCommand(Guid UserId, Guid CourseId) : IRequest<MutationResult>;

public sealed class RemoveEnrollmentCommandHandler(IApplicationDbContext db, IAuditEventPublisher auditEvents)
    : IRequestHandler<RemoveEnrollmentCommand, MutationResult>
{
    public async Task<MutationResult> Handle(RemoveEnrollmentCommand request, CancellationToken cancellationToken)
    {
        var enrollment = await db.Enrollments
            .Include(e => e.User)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(
                e => e.UserId == request.UserId && e.CourseId == request.CourseId,
                cancellationToken);
        if (enrollment is null)
            return MutationResult.Fail(AppErrors.EnrollmentNotFound, FailureKind.NotFound);

        var meta = AuditJson.Serialize(new
        {
            eventType = "CourseUnenrollment",
            enrollmentId = enrollment.Id,
            userId = enrollment.UserId,
            userEmail = enrollment.User?.Email,
            userFullName = enrollment.User?.FullName,
            courseId = enrollment.CourseId,
            courseTitle = enrollment.Course?.Title,
            enrolledAtUtc = enrollment.EnrolledAt
        });

        db.Enrollments.Remove(enrollment);
        await db.SaveChangesAsync(cancellationToken);

        await auditEvents.PublishAsync(
            new AuditEvent(
                request.UserId,
                AuditActions.UnenrollCourse,
                nameof(Course),
                request.CourseId,
                DateTime.UtcNow,
                meta),
            cancellationToken);

        return MutationResult.Ok();
    }
}
