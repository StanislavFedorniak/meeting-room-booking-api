using System.ComponentModel.DataAnnotations;

namespace MeetingRoomBooking.Api.Validation;

/// <summary>
/// A <see cref="decimal"/> must not have more significant decimal places than allowed; trailing zeros are fine.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class MaxDecimalPlacesAttribute : ValidationAttribute
{
    public MaxDecimalPlacesAttribute(int places)
        : base($"The field {{0}} must have at most {places} decimal places.")
    {
        Places = places;
    }

    public int Places { get; }

    public override bool IsValid(object? value) =>
        value is not decimal amount || decimal.Round(amount, Places) == amount;
}
