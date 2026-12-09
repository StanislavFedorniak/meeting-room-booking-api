using MeetingRoomBooking.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetingRoomBooking.Data.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    private const int StatusMaxLength = 20;

    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.Provider)
            .HasMaxLength(Payment.ProviderMaxLength)
            .IsRequired();

        builder.Property(payment => payment.ProviderReference)
            .HasMaxLength(Payment.ProviderReferenceMaxLength)
            .IsRequired();

        builder.Property(payment => payment.CheckoutUrl)
            .HasMaxLength(Payment.CheckoutUrlMaxLength)
            .IsRequired();

        builder.Property(payment => payment.Status)
            .HasConversion<string>()
            .HasMaxLength(StatusMaxLength);

        builder.Property(payment => payment.Amount).HasPrecision(14, 2);
        builder.Property(payment => payment.Currency).HasMaxLength(3).IsFixedLength();
        builder.Property(payment => payment.AmountEur).HasPrecision(18, 2);

        builder.Property<uint>("Version").IsRowVersion();

        builder.HasIndex(payment => new { payment.Provider, payment.ProviderReference }).IsUnique();

        builder.HasOne(payment => payment.Booking)
            .WithMany()
            .HasForeignKey(payment => payment.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(payment => payment.Notifications)
            .WithOne()
            .HasForeignKey(notification => notification.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(payment => payment.Notifications).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
