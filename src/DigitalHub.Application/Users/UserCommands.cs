using DigitalHub.Application.Auditing;
using DigitalHub.Application.Abstractions;
using DigitalHub.Application.Common;
using DigitalHub.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Users;

public sealed record CreateUserCommand(string Email, string FullName, string Password, string Role)
    : IRequest<MutationResult<Guid>>;

public sealed record UpdateUserCommand(Guid Id, string Email, string FullName) : IRequest<MutationResult>;
public sealed record DeleteUserCommand(Guid Id) : IRequest<MutationResult>;

public sealed class CreateUserCommandHandler(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    ICurrentUserService currentUser,
    IAuditEventPublisher auditEvents)
    : IRequestHandler<CreateUserCommand, MutationResult<Guid>>
{
    public async Task<MutationResult<Guid>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        if (!await EnsureCallerMayAssignRoleAsync(request.Role, cancellationToken))
            return MutationResult<Guid>.Fail(AppErrors.CannotAssignRole, FailureKind.Forbidden);

        var roleName = request.Role.Trim();
        if (!await roleManager.RoleExistsAsync(roleName))
            return MutationResult<Guid>.Fail("Unknown role.", FailureKind.BadRequest);

        var email = request.Email.Trim();

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return MutationResult<Guid>.Fail(AppErrors.EmailAlreadyRegistered, FailureKind.Conflict);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            EmailConfirmed = true
        };

        var create = await userManager.CreateAsync(user, request.Password);
        if (!create.Succeeded)
        {
            var message = string.Join(" ", create.Errors.Select(e => e.Description));
            return MutationResult<Guid>.Fail(message);
        }

        await userManager.AddToRoleAsync(user, roleName);

        var meta = AuditJson.Serialize(new
        {
            eventType = "UserCreated",
            userId = user.Id,
            email = user.Email,
            fullName = user.FullName,
            role = roleName
        });

        await auditEvents.PublishAsync(
            new AuditEvent(user.Id, AuditActions.CreateUser, "User", user.Id, DateTime.UtcNow, meta),
            cancellationToken);

        return MutationResult<Guid>.Ok(user.Id);
    }

    private Task<bool> EnsureCallerMayAssignRoleAsync(string requestedRole, CancellationToken cancellationToken)
    {
        var role = requestedRole.Trim();
        if (currentUser.IsInRole(AppRoles.Admin))
            return Task.FromResult(true);

        if (!currentUser.IsInRole(AppRoles.StudentAffairs))
            return Task.FromResult(false);

        return Task.FromResult(role == AppRoles.User);
    }
}

public sealed class UpdateUserCommandHandler(
    IApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuditEventPublisher auditEvents)
    : IRequestHandler<UpdateUserCommand, MutationResult>
{
    public async Task<MutationResult> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.Id.ToString());
        if (user is null)
            return MutationResult.Fail(AppErrors.UserNotFound, FailureKind.NotFound);

        var email = request.Email.Trim();
        var normalizedEmail = userManager.NormalizeEmail(email);
        var taken = await db.Users.AnyAsync(
            u => u.Id != request.Id && u.NormalizedEmail == normalizedEmail,
            cancellationToken);
        if (taken)
            return MutationResult.Fail(AppErrors.EmailInUseByOtherUser, FailureKind.Conflict);

        var before = new { user.Email, user.FullName };

        user.Email = email;
        user.UserName = email;
        user.NormalizedEmail = normalizedEmail;
        user.NormalizedUserName = userManager.NormalizeName(email);
        user.FullName = request.FullName.Trim();

        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            var message = string.Join(" ", update.Errors.Select(e => e.Description));
            return MutationResult.Fail(message);
        }

        var meta = AuditJson.Serialize(new
        {
            eventType = "UserUpdated",
            userId = user.Id,
            before,
            after = new { user.Email, user.FullName }
        });

        await auditEvents.PublishAsync(
            new AuditEvent(user.Id, AuditActions.UpdateUser, "User", user.Id, DateTime.UtcNow, meta),
            cancellationToken);

        return MutationResult.Ok();
    }
}

public sealed class DeleteUserCommandHandler(
    UserManager<ApplicationUser> userManager,
    IApplicationDbContext db,
    IAuditEventPublisher auditEvents)
    : IRequestHandler<DeleteUserCommand, MutationResult>
{
    public async Task<MutationResult> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.Id.ToString());
        if (user is null)
            return MutationResult.Fail(AppErrors.UserNotFound, FailureKind.NotFound);

        var enrollmentCount = await db.Enrollments.AsNoTracking()
            .CountAsync(e => e.UserId == user.Id, cancellationToken);
        var paymentCount = await db.Payments.AsNoTracking()
            .CountAsync(p => p.UserId == user.Id, cancellationToken);

        var meta = AuditJson.Serialize(new
        {
            eventType = "UserDeleted",
            userId = user.Id,
            email = user.Email,
            fullName = user.FullName,
            enrollmentCount,
            paymentCount
        });

        var delete = await userManager.DeleteAsync(user);
        if (!delete.Succeeded)
        {
            var message = string.Join(" ", delete.Errors.Select(e => e.Description));
            return MutationResult.Fail(message);
        }

        await auditEvents.PublishAsync(
            new AuditEvent(request.Id, AuditActions.DeleteUser, "User", request.Id, DateTime.UtcNow, meta),
            cancellationToken);

        return MutationResult.Ok();
    }
}
