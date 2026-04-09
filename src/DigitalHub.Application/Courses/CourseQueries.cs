using DigitalHub.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Courses;

public sealed record GetCoursesQuery : IRequest<IReadOnlyList<CourseListDto>>;
public sealed record GetCourseByIdQuery(Guid Id) : IRequest<CourseDetailDto?>;

public sealed record CourseListDto(Guid Id, string Title, decimal Price, int EnrollmentCount, int PaymentCount);
public sealed record CourseDetailDto(Guid Id, string Title, decimal Price, int EnrollmentCount, int PaymentCount);

public sealed class GetCoursesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCoursesQuery, IReadOnlyList<CourseListDto>>
{
    public async Task<IReadOnlyList<CourseListDto>> Handle(GetCoursesQuery request, CancellationToken cancellationToken)
    {
        return await db.Courses
            .AsNoTracking()
            .OrderBy(c => c.Title)
            .Select(c => new CourseListDto(
                c.Id,
                c.Title,
                c.Price,
                c.Enrollments.Count,
                c.Payments.Count))
            .ToListAsync(cancellationToken);
    }
}

public sealed class GetCourseByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCourseByIdQuery, CourseDetailDto?>
{
    public async Task<CourseDetailDto?> Handle(GetCourseByIdQuery request, CancellationToken cancellationToken)
    {
        return await db.Courses
            .AsNoTracking()
            .Where(c => c.Id == request.Id)
            .Select(c => new CourseDetailDto(
                c.Id,
                c.Title,
                c.Price,
                c.Enrollments.Count,
                c.Payments.Count))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
