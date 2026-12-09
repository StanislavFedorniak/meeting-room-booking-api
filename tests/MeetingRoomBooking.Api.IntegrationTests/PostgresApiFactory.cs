using MeetingRoomBooking.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(MeetingRoomBooking.Api.IntegrationTests.PostgresApiFactory))]

// All tests share one database and clear bookings before each test, so they must not run in parallel.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace MeetingRoomBooking.Api.IntegrationTests;

/// <summary>
/// Hosts the API against a real PostgreSQL container shared by the whole test run.
/// The API applies migrations on startup (Development environment).
/// </summary>
public sealed class PostgresApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>
    /// The fixed "now" every test starts from; the dates used in tests lie after it.
    /// </summary>
    public static readonly DateTimeOffset DefaultUtcNow = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public TestTimeProvider Time { get; } = new(DefaultUtcNow);

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync(TestContext.Current.CancellationToken);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    /// <summary>
    /// Deletes all bookings and resets the clock so each test starts from the seeded rooms at <see cref="DefaultUtcNow"/>.
    /// </summary>
    public async Task ResetBookingsAsync(CancellationToken cancellationToken)
    {
        Time.UtcNow = DefaultUtcNow;

        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        await dbContext.Bookings.ExecuteDeleteAsync(cancellationToken);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Time));
    }
}
