using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingRoomBooking.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPaidRoomsAndPaymentLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PricePerHourEur",
                table: "Rooms",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaymentDueAtUtc",
                table: "Bookings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 1,
                column: "PricePerHourEur",
                value: null);

            migrationBuilder.UpdateData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 2,
                column: "PricePerHourEur",
                value: null);

            migrationBuilder.UpdateData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 3,
                column: "PricePerHourEur",
                value: null);

            migrationBuilder.InsertData(
                table: "Rooms",
                columns: new[] { "Id", "Capacity", "Name", "PricePerHourEur" },
                values: new object[] { 4, 10, "Sirius", 25.00m });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_PaymentDueAtUtc",
                table: "Bookings",
                column: "PaymentDueAtUtc",
                filter: "\"Status\" = 'PendingPayment'");

            migrationBuilder.Sql(
                """
                ALTER TABLE "Bookings" DROP CONSTRAINT "EX_Bookings_RoomId_ActiveTimeRange";

                UPDATE "Bookings" SET "Status" = 'Confirmed' WHERE "Status" = 'Active';

                ALTER TABLE "Bookings"
                ADD CONSTRAINT "EX_Bookings_RoomId_SlotTimeRange"
                EXCLUDE USING gist ("RoomId" WITH =, tstzrange("StartUtc", "EndUtc", '[)') WITH &&)
                WHERE ("Status" IN ('PendingPayment', 'Confirmed'));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ALTER TABLE "Bookings" DROP CONSTRAINT "EX_Bookings_RoomId_SlotTimeRange";

                DELETE FROM "Bookings" WHERE "RoomId" = 4;

                UPDATE "Bookings" SET "Status" = 'Active' WHERE "Status" = 'Confirmed';
                UPDATE "Bookings" SET "Status" = 'Cancelled' WHERE "Status" IN ('PendingPayment', 'PaymentFailed', 'Expired');

                ALTER TABLE "Bookings"
                ADD CONSTRAINT "EX_Bookings_RoomId_ActiveTimeRange"
                EXCLUDE USING gist ("RoomId" WITH =, tstzrange("StartUtc", "EndUtc", '[)') WITH &&)
                WHERE ("Status" = 'Active');
                """);

            migrationBuilder.DropIndex(
                name: "IX_Bookings_PaymentDueAtUtc",
                table: "Bookings");

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DropColumn(
                name: "PricePerHourEur",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "PaymentDueAtUtc",
                table: "Bookings");
        }
    }
}
