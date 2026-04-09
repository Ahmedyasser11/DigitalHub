using DigitalHub.Application.Auditing;
using DigitalHub.Application.Abstractions;
using DigitalHub.Application.Common;
using DigitalHub.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Courses;

public sealed record CreateCourseCommand(string Title, decimal Price) : IRequest<MutationResult<Guid>>;
public sealed record UpdateCourseCommand(Guid Id, string Title, decimal Price) : IRequest<MutationResult>;
public sealed record DeleteCourseCommand(Guid Id) : IRequest<MutationResult>;

public sealed class CreateCourseCommandHandler(IApplicationDbContext db, IAuditEventPublisher auditEvents)
    : IRequestHandler<CreateCourseCommand, MutationResult<Guid>>
{
    public async Task<MutationResult<Guid>> Handle(CreateCourseCommand request, CancellationToken cancellationToken)
    {
        if (request.Price < 0)
            return MutationResult<Guid>.Fail(AppErrors.PriceNegative);

        var course = new Course
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Price = request.Price
        };

        db.Courses.Add(course);
        await db.SaveChangesAsync(cancellationToken);

        var meta = AuditJson.Serialize(new
        {
            eventType = "CourseCreated",
            courseId = course.Id,
            title = course.Title,
            price = course.Price,
            currency = "USD"
        });

        await auditEvents.PublishAsync(
            new AuditEvent(AuditActor.Catalog, AuditActions.CreateCourse, nameof(Course), course.Id, DateTime.UtcNow, meta),
            cancellationToken);

        return MutationResult<Guid>.Ok(course.Id);
    }
}

public sealed class UpdateCourseCommandHandler(IApplicationDbContext db, IAuditEventPublisher auditEvents)
    : IRequestHandler<UpdateCourseCommand, MutationResult>
{
    public async Task<MutationResult> Handle(UpdateCourseCommand request, CancellationToken cancellationToken)
    {
        if (request.Price < 0)
            return MutationResult.Fail(AppErrors.PriceNegative);

        var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);
        if (course is null)
            return MutationResult.Fail(AppErrors.CourseNotFound, FailureKind.NotFound);

        var before = new { course.Title, course.Price };
        course.Title = request.Title.Trim();
        course.Price = request.Price;
        await db.SaveChangesAsync(cancellationToken);

        var meta = AuditJson.Serialize(new
        {
            eventType = "CourseUpdated",
            courseId = course.Id,
            before,
            after = new { course.Title, course.Price }
        });

        await auditEvents.PublishAsync(
            new AuditEvent(AuditActor.Catalog, AuditActions.UpdateCourse, nameof(Course), course.Id, DateTime.UtcNow, meta),
            cancellationToken);

        return MutationResult.Ok();
    }
}

public sealed class DeleteCourseCommandHandler(IApplicationDbContext db, IAuditEventPublisher auditEvents)
    : IRequestHandler<DeleteCourseCommand, MutationResult>
{
    public async Task<MutationResult> Handle(DeleteCourseCommand request, CancellationToken cancellationToken)
    {
        var course = await db.Courses
            .Include(c => c.Enrollments)
            .Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);
        if (course is null)
            return MutationResult.Fail(AppErrors.CourseNotFound, FailureKind.NotFound);

        var meta = AuditJson.Serialize(new
        {
            eventType = "CourseDeleted",
            courseId = course.Id,
            title = course.Title,
            price = course.Price,
            enrollmentCount = course.Enrollments.Count,
            paymentCount = course.Payments.Count
        });

        db.Courses.Remove(course);
        await db.SaveChangesAsync(cancellationToken);

        await auditEvents.PublishAsync(
            new AuditEvent(AuditActor.Catalog, AuditActions.DeleteCourse, nameof(Course), request.Id, DateTime.UtcNow, meta),
            cancellationToken);

        return MutationResult.Ok();
    }
}
