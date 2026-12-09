using MeetingRoomBooking.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetingRoomBooking.Data.Configurations;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public const int NameMaxLength = 100;

    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.HasKey(room => room.Id);

        builder.Property(room => room.Name)
            .HasMaxLength(NameMaxLength)
            .IsRequired();

        builder.Property(room => room.PricePerHourEur).HasPrecision(10, 2);

        builder.Ignore(room => room.IsPaid);

        builder.HasIndex(room => room.Name).IsUnique();

        builder.HasData(
            new { Id = 1, Name = "Orion", Capacity = 4 },
            new { Id = 2, Name = "Vega", Capacity = 8 },
            new { Id = 3, Name = "Andromeda", Capacity = 16 },
            new { Id = 4, Name = "Sirius", Capacity = 10, PricePerHourEur = (decimal?)25.00m });
    }
}
