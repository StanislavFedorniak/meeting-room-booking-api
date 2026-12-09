using MeetingRoomBooking.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetingRoomBooking.Data.Configurations;

internal sealed class PaymentNotificationRecordConfiguration : IEntityTypeConfiguration<PaymentNotificationRecord>
{
    private const int OutcomeMaxLength = 20;

    public void Configure(EntityTypeBuilder<PaymentNotificationRecord> builder)
    {
        builder.ToTable("PaymentNotifications");

        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.Outcome)
            .HasConversion<string>()
            .HasMaxLength(OutcomeMaxLength);

        builder.Property(notification => notification.Amount).HasPrecision(14, 2);
        builder.Property(notification => notification.Currency).HasMaxLength(3).IsFixedLength();
    }
}
