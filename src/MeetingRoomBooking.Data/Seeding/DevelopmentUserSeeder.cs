using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingRoomBooking.Data.Seeding;

/// <summary>
/// Adds test users with known passwords. Called in the Development environment only, so these accounts never
/// reach the migrations or a production database. The credentials are listed in the README.
/// </summary>
public static class DevelopmentUserSeeder
{
    public const string Password = "Password123!";

    private static readonly (string Email, string DisplayName, UserRole Role)[] s_users =
    [
        ("alice@example.com", "Alice", UserRole.User),
        ("bob@example.com", "Bob", UserRole.User),
        ("admin@example.com", "Admin", UserRole.Admin),
    ];

    public static IReadOnlyList<string> Emails { get; } = s_users.Select(user => user.Email).ToArray();

    public static async Task SeedDevelopmentUsersAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var nowUtc = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;

        var existing = await dbContext.Users
            .Where(user => Emails.Contains(user.Email))
            .Select(user => user.Email)
            .ToListAsync(cancellationToken);

        foreach (var (email, displayName, role) in s_users.Where(user => !existing.Contains(user.Email)))
        {
            dbContext.Users.Add(new User(email, passwordHasher.Hash(Password), displayName, role, nowUtc));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
