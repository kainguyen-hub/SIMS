using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SIMS.Application;
using SIMS.Domain;

namespace SIMS.Infrastructure;

public sealed class AccountService(
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles,
    SimsDbContext db) : IAccountService
{
    public async Task<Result> CreateAsync(
        CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Role is not (UserRole.Lecturer or UserRole.Student))
        {
            return Result.Failure(
                "INVALID_ROLE",
                "Only Lecturer and Student accounts can be created.");
        }

        if (await users.FindByEmailAsync(request.Email) is not null)
        {
            return Result.Failure(
                "ACCOUNT_EXISTS",
                "An account with this email already exists.");
        }

        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
        {
            return Result.Failure("REQUIRED", "This field is required.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true
        };

        var identityResult = await users.CreateAsync(user, request.Password);

        if (!identityResult.Succeeded)
        {
            return Result.Failure(
                "IDENTITY_VALIDATION",
                string.Join(" ", identityResult.Errors.Select(x => x.Description)));
        }

        var roleName = request.Role.ToString();
        var roleResult = await users.AddToRoleAsync(user, roleName);

        if (!roleResult.Succeeded)
        {
            return Result.Failure(
                "ROLE_ASSIGNMENT_FAILED",
                string.Join(" ", roleResult.Errors.Select(x => x.Description)));
        }

        if (request.Role == UserRole.Student)
        {
            if (!request.StudentId.HasValue)
            {
                return Result.Failure("STUDENT_REQUIRED", "Please select a student.");
            }

            var student = await db.Students
                .SingleOrDefaultAsync(
                    x => x.StudentId == request.StudentId.Value,
                    cancellationToken);

            if (student is null)
            {
                return Result.Failure("STUDENT_NOT_FOUND", "Student was not found.");
            }

            if (student.ApplicationUserId is not null)
            {
                return Result.Failure(
                    "STUDENT_ACCOUNT_EXISTS",
                    "This student already has an account.");
            }

            student.ApplicationUserId = user.Id;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.StaffNumber))
            {
                return Result.Failure(
                    "STAFF_NUMBER_REQUIRED",
                    "Staff number is required.");
            }

            if (await db.Lecturers.AnyAsync(
                    x => x.StaffNumber == request.StaffNumber,
                    cancellationToken))
            {
                return Result.Failure(
                    "STAFF_NUMBER_EXISTS",
                    "Staff number already exists.");
            }

            db.Lecturers.Add(
                new Lecturer
                {
                    StaffNumber = request.StaffNumber,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Email = request.Email,
                    ApplicationUserId = user.Id
                });
        }

        var channelNames = new[] { "All", roleName };
        var channels = await db.AnnouncementChannels
            .Where(x => channelNames.Contains(x.Name))
            .ToListAsync(cancellationToken);

        foreach (var channel in channels)
        {
            db.ChannelSubscriptions.Add(
                new ChannelSubscription
                {
                    ApplicationUserId = user.Id,
                    ChannelId = channel.ChannelId
                });
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<StudentDto>> ListStudentsWithoutAccountAsync(
        CancellationToken cancellationToken) => await db.Students
        .AsNoTracking()
        .Where(x => x.ApplicationUserId == null)
        .OrderBy(x => x.StudentCode)
        .Select(
            x => new StudentDto(
                x.StudentId,
                x.StudentCode,
                x.FirstName,
                x.LastName,
                x.Email,
                x.DateOfBirth,
                x.ProgramId,
                x.Program.ProgramCode,
                x.Program.ProgramName))
        .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AccountDto>> ListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var usersPage = await users.Users
            .AsNoTracking()
            .OrderBy(x => x.Email)
            .Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100))
            .Take(Math.Clamp(pageSize, 1, 100))
            .ToListAsync(cancellationToken);

        var result = new List<AccountDto>(usersPage.Count);

        foreach (var user in usersPage)
        {
            var userRoles = await users.GetRolesAsync(user);
            var role = userRoles.FirstOrDefault() ?? "Unassigned";
            var linked = role == "Student"
                ? await db.Students
                    .AsNoTracking()
                    .Where(x => x.ApplicationUserId == user.Id)
                    .Select(x => x.StudentCode + " - " + x.FirstName + " " + x.LastName)
                    .SingleOrDefaultAsync(cancellationToken)
                : role == "Lecturer"
                    ? await db.Lecturers
                        .AsNoTracking()
                        .Where(x => x.ApplicationUserId == user.Id)
                        .Select(x => x.StaffNumber + " - " + x.FirstName + " " + x.LastName)
                        .SingleOrDefaultAsync(cancellationToken)
                    : "";

            result.Add(
                new AccountDto(
                    user.Email ?? user.UserName ?? "",
                    role,
                    linked ?? "",
                    null));
        }

        return result;
    }
}
