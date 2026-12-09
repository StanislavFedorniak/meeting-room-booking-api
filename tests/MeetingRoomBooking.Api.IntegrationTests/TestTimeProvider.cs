namespace MeetingRoomBooking.Api.IntegrationTests;

/// <summary>
/// A clock the tests set explicitly, in either direction.
/// </summary>
public sealed class TestTimeProvider : TimeProvider
{
    public TestTimeProvider(DateTimeOffset utcNow)
    {
        UtcNow = utcNow;
    }

    public DateTimeOffset UtcNow { get; set; }

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
