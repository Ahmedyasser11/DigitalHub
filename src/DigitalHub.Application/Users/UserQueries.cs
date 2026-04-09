using DigitalHub.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Users;

public sealed record GetUsersQuery : IRequest<IReadOnlyList<UserListDto>>;
public sealed record GetUserByIdQuery(Guid Id) : IRequest<UserDetailDto?>;

public sealed record UserListDto(Guid Id, string Email, string FullName, int EnrollmentCount, int PaymentCount);
public sealed record UserDetailDto(Guid Id, string Email, string FullName, int EnrollmentCount, int PaymentCount);

public sealed class GetUsersQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetUsersQuery, IReadOnlyList<UserListDto>>
{
    public async Task<IReadOnlyList<UserListDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        return await db.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .Select(u => new UserListDto(
                u.Id,
                u.Email ?? string.Empty,
                u.FullName,
                u.Enrollments.Count,
                u.Payments.Count))
            .ToListAsync(cancellationToken);
    }
}

public sealed class GetUserByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetUserByIdQuery, UserDetailDto?>
{
    public async Task<UserDetailDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        return await db.Users
            .AsNoTracking()
            .Where(u => u.Id == request.Id)
            .Select(u => new UserDetailDto(
                u.Id,
                u.Email ?? string.Empty,
                u.FullName,
                u.Enrollments.Count,
                u.Payments.Count))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
