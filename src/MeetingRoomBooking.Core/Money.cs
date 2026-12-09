namespace MeetingRoomBooking.Core;

public static class Money
{
    public const string Eur = "EUR";

    /// <summary>The single rounding rule for money: 2 decimals, banker's rounding.</summary>
    public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.ToEven);
}
