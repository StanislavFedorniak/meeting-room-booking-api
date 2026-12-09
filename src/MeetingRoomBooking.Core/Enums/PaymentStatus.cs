namespace MeetingRoomBooking.Core.Enums;

public enum PaymentStatus
{
    /// <summary>Started at the provider, waiting for its notification.</summary>
    Pending,

    /// <summary>Paid; the booking is confirmed.</summary>
    Succeeded,

    /// <summary>The provider reported a failed payment.</summary>
    Failed,

    /// <summary>Money was received but did not confirm the booking (late, or a different amount): refund manually.</summary>
    RefundRequired,
}
