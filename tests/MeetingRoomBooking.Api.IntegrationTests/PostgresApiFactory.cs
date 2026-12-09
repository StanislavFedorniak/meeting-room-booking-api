using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeetingRoomBooking.Api.Auth;
using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;
using MeetingRoomBooking.Core.Ports;
using MeetingRoomBooking.Data;
using MeetingRoomBooking.Data.Seeding;
using MeetingRoomBooking.Services.Bookings;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(MeetingRoomBooking.Api.IntegrationTests.PostgresApiFactory))]

// All tests share one database and clear it before each test, so they must not run in parallel.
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

    public FakeExchangeRateProvider ExchangeRates { get; } = new();

    /// <summary>
    /// Runs the expiry sweep once, as the background worker would; the worker itself never ticks during a test run.
    /// </summary>
    public async Task<int> RunExpirySweepAsync(CancellationToken cancellationToken)
    {
        await using var scope = Services.CreateAsyncScope();
        var expiryService = scope.ServiceProvider.GetRequiredService<IBookingExpiryService>();

        return await expiryService.ExpireOverdueAsync(null, cancellationToken);
    }

    /// <summary>
    /// A notification signed by the mock provider exactly as it would arrive at the notification endpoint.
    /// </summary>
    public RawPaymentNotification CreateMockNotification(
        string reference, PaymentOutcome outcome, decimal amount, string currency)
    {
        var simulator = Services.GetRequiredKeyedService<IPaymentSimulator>("mock");

        return simulator.CreateNotification(new PaymentNotification(reference, outcome, amount, currency));
    }

    /// <summary>
    /// The stored payment with its received notifications.
    /// </summary>
    public async Task<Payment> GetPaymentAsync(string reference, CancellationToken cancellationToken)
    {
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

        return await dbContext.Payments
            .AsNoTracking()
            .Include(payment => payment.Notifications)
            .SingleAsync(payment => payment.ProviderReference == reference, cancellationToken);
    }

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
    /// Deletes all payments, bookings and registered users and resets the clock and exchange rates, so each test starts
    /// from the seeded rooms and users at <see cref="DefaultUtcNow"/>.
    /// </summary>
    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        Time.UtcNow = DefaultUtcNow;
        ExchangeRates.Reset();

        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        await dbContext.Payments.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Bookings.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Users
            .Where(user => !DevelopmentUserSeeder.Emails.Contains(user.Email))
            .ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>
    /// A client that sends the access token obtained from the real login endpoint.
    /// </summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password = TestUsers.Password)
    {
        var client = CreateClient();
        var token = await LoginAsync(client, email, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    public static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email, password }, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);

        return login!.AccessToken;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.UseSetting("Bookings:ExpirySweepInterval", "1.00:00:00");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Time);
            services.AddSingleton<IExchangeRateProvider>(ExchangeRates);
        });
    }
}
