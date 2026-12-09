namespace MeetingRoomBooking.Services.Pricing;

public sealed record ConvertedAmount
{
    public ConvertedAmount(decimal amountEur, decimal rate, DateOnly rateDate)
    {
        AmountEur = amountEur;
        Rate = rate;
        RateDate = rateDate;
    }

    public decimal AmountEur { get; }

    public decimal Rate { get; }

    public DateOnly RateDate { get; }
}
