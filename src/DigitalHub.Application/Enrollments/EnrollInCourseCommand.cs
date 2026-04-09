using DigitalHub.Application.Auditing;
using DigitalHub.Application.Abstractions;
using DigitalHub.Application.Common;
using DigitalHub.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Enrollments;

public sealed record EnrollInCourseCommand(Guid UserId, Guid CourseId) : IRequest<EnrollInCourseResult>;

public sealed class EnrollInCourseResult
{
    public bool Succeeded { get; init; }
    public Guid? EnrollmentId { get; init; }
    public string? Error { get; init; }
    public FailureKind Kind { get; init; }

    public static EnrollInCourseResult Success(Guid enrollmentId) =>
        new() { Succeeded = true, EnrollmentId = enrollmentId };

    public static EnrollInCourseResult Fail(string error, FailureKind kind = FailureKind.BadRequest) =>
        new() { Succeeded = false, Error = error, Kind = kind };
}

public sealed class EnrollInCourseCommandHandler(
    IApplicationDbContext db,
    IAuditEventPublisher auditEvents) : IRequestHandler<EnrollInCourseCommand, EnrollInCourseResult>
{
    public async Task<EnrollInCourseResult> Handle(EnrollInCourseCommand request, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);
        if (user is null)
            return EnrollInCourseResult.Fail(AppErrors.UserNotFound, FailureKind.NotFound);

        var course = await db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null)
            return EnrollInCourseResult.Fail(AppErrors.CourseNotFound, FailureKind.NotFound);

        var already = await db.Enrollments.AnyAsync(
            e => e.UserId == request.UserId && e.CourseId == request.CourseId,
            cancellationToken);
        if (already)
            return EnrollInCourseResult.Fail(AppErrors.AlreadyEnrolled, FailureKind.Conflict);

        var enrollment = new Enrollment
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            CourseId = request.CourseId,
            EnrolledAt = DateTime.UtcNow
        };

        db.Enrollments.Add(enrollment);
        await db.SaveChangesAsync(cancellationToken);

        var hasPaid = await db.Payments.AsNoTracking().AnyAsync(
            p => p.UserId == request.UserId && p.CourseId == request.CourseId,
            cancellationToken);

        var metadata = AuditJson.Serialize(new
        {
            eventType = "CourseEnrollment",
            enrollmentId = enrollment.Id,
            userId = user.Id,
            userEmail = user.Email,
            userFullName = user.FullName,
            courseId = course.Id,
            courseTitle = course.Title,
            coursePrice = course.Price,
            enrolledAtUtc = enrollment.EnrolledAt,
            userHadPaidForCourse = hasPaid,
            note = hasPaid
                ? "Payment on file before enrollment."
                : "No payment on file at enrollment time."
        });

        await auditEvents.PublishAsync(
            new AuditEvent(
                request.UserId,
                AuditActions.EnrollCourse,
                nameof(Course),
                request.CourseId,
                DateTime.UtcNow,
                metadata),
            cancellationToken);

        return EnrollInCourseResult.Success(enrollment.Id);
    }
}
