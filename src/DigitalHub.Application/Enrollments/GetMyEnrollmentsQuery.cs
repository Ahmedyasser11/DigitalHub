using DigitalHub.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Enrollments;

public sealed record GetMyEnrollmentsQuery : IRequest<IReadOnlyList<MyEnrollmentDto>>;

public sealed record MyEnrollmentDto(Guid EnrollmentId, Guid CourseId, string CourseTitle, DateTime EnrolledAtUtc);

public sealed class GetMyEnrollmentsQueryHandler(IApplicationDbContext db, ICurrentUserService current)
    : IRequestHandler<GetMyEnrollmentsQuery, IReadOnlyList<MyEnrollmentDto>>
{
    public async Task<IReadOnlyList<MyEnrollmentDto>> Handle(GetMyEnrollmentsQuery request, CancellationToken cancellationToken)
    {
        if (current.UserId is not { } userId)
            return Array.Empty<MyEnrollmentDto>();

        return await (
            from e in db.Enrollments.AsNoTracking()
            join c in db.Courses.AsNoTracking() on e.CourseId equals c.Id
            where e.UserId == userId
            orderby e.EnrolledAt descending
            select new MyEnrollmentDto(e.Id, c.Id, c.Title, e.EnrolledAt)
        ).ToListAsync(cancellationToken);
    }
}
