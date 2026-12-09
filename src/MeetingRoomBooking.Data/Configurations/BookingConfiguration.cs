using MeetingRoomBooking.Core.Entities;
using MeetingRoomBooking.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetingRoomBooking.Data.Configurations;

internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    private const int StatusMaxLength = 20;

    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.HasKey(booking => booking.Id);

        builder.Property(booking => booking.Title)
            .HasMaxLength(Booking.TitleMaxLength)
            .IsRequired();

        builder.Property(booking => booking.Status)
            .HasConversion<string>()
            .HasMaxLength(StatusMaxLength);

        builder.Property(booking => booking.PriceEur).HasPrecision(10, 2);
        builder.Property(booking => booking.Amount).HasPrecision(14, 2);
        builder.Property(booking => booking.Currency).HasMaxLength(3).IsFixedLength();
        builder.Property(booking => booking.AmountEur).HasPrecision(18, 2);
        builder.Property(booking => booking.ExchangeRate).HasPrecision(20, 12);
        builder.Ignore(booking => booking.Charge);

        builder.Property<uint>("Version").IsRowVersion();

        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(booking => booking.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(booking => booking.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(booking => booking.HoldsSlot);

        builder.HasIndex(booking => new { booking.RoomId, booking.StartUtc });

        builder.HasIndex(booking => booking.PaymentDueAtUtc)
            .HasFilter($"\"Status\" = '{nameof(BookingStatus.PendingPayment)}'");
    }
}
