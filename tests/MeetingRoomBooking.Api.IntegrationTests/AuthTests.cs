using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeetingRoomBooking.Api.Auth;
using MeetingRoomBooking.Api.Users;
using Microsoft.AspNetCore.Mvc;

namespace MeetingRoomBooking.Api.IntegrationTests;

public sealed class AuthTests : IAsyncLifetime
{
    private const string ProblemJson = "application/problem+json";

    private readonly PostgresApiFactory _factory;

    public AuthTests(PostgresApiFactory factory)
    {
        _factory = factory;
    }

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetRooms_WithoutToken_Returns401ProblemDetails()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/rooms", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetRooms_WithInvalidToken_Returns401()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");

        using var response = await client.GetAsync("/api/rooms", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenThatGrantsAccess()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var login = await client.PostAsJsonAsync(
            "/api/auth/login", new { email = "Alice@Example.com", password = TestUsers.Password }, ct);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>(ct);
        Assert.NotNull(body);
        Assert.Equal(TestUsers.Alice, body.User.Email);
        Assert.Equal("User", body.User.Role);
        Assert.Equal(PostgresApiFactory.DefaultUtcNow.UtcDateTime.AddHours(1), body.ExpiresAtUtc);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        using var rooms = await client.GetAsync("/api/rooms", ct);
        Assert.Equal(HttpStatusCode.OK, rooms.StatusCode);
    }

    [Theory]
    [InlineData(TestUsers.Alice, "wrong-password")]
    [InlineData("nobody@example.com", TestUsers.Password)]
    public async Task Login_InvalidCredentials_ReturnsSame401(string email, string password)
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password }, ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        Assert.Equal("Invalid email or password.", problem?.Detail);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsUserFromToken()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Admin);

        var me = await client.GetFromJsonAsync<UserResponse>("/api/users/me", TestContext.Current.CancellationToken);

        Assert.NotNull(me);
        Assert.Equal(TestUsers.Admin, me.Email);
        Assert.Equal("Admin", me.Role);
    }

    [Fact]
    public async Task Request_WithExpiredToken_Returns401()
    {
        using var client = await _factory.CreateAuthenticatedClientAsync(TestUsers.Alice);

        _factory.Time.UtcNow = PostgresApiFactory.DefaultUtcNow.AddHours(1);

        using var response = await client.GetAsync("/api/rooms", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_NewUser_Returns201AndUserCanLogIn()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = "Carol@Example.com", password = "Secret-123", displayName = " Carol " },
            ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/users/me", response.Headers.Location?.AbsolutePath);
        var user = await response.Content.ReadFromJsonAsync<UserResponse>(ct);
        Assert.NotNull(user);
        Assert.Equal("carol@example.com", user.Email);
        Assert.Equal("Carol", user.DisplayName);
        Assert.Equal("User", user.Role);

        var token = await PostgresApiFactory.LoginAsync(client, "carol@example.com", "Secret-123");
        Assert.False(string.IsNullOrEmpty(token));
    }

    [Fact]
    public async Task Register_EmailAlreadyRegisteredInAnyCase_Returns409()
    {
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = "ALICE@example.com", password = "Secret-123", displayName = "Another Alice" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("not-an-email", "Secret-123", "Carol", "Email")]
    [InlineData("carol@example.com", "short", "Carol", "Password")]
    [InlineData("carol@example.com", "Secret-123", "  ", "DisplayName")]
    public async Task Register_InvalidInput_Returns400ValidationProblemDetails(
        string email, string password, string displayName, string expectedErrorKey)
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { email, password, displayName }, ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
        Assert.NotNull(problem);
        Assert.Contains(problem.Errors.Keys, key => key.Equals(expectedErrorKey, StringComparison.OrdinalIgnoreCase));
    }
}
