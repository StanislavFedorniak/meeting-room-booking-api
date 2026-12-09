using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingRoomBooking.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingOwner : Migration
    {
        private const string LegacyOwnerEmail = "legacy-owner@system.local";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OwnerId",
                table: "Bookings",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                $"""
                INSERT INTO "Users" ("Email", "PasswordHash", "DisplayName", "Role", "CreatedAtUtc")
                SELECT '{LegacyOwnerEmail}', '', 'Legacy owner', 'User', now()
                WHERE EXISTS (SELECT 1 FROM "Bookings")
                  AND NOT EXISTS (SELECT 1 FROM "Users" WHERE "Email" = '{LegacyOwnerEmail}');

                UPDATE "Bookings"
                SET "OwnerId" = (SELECT "Id" FROM "Users" WHERE "Email" = '{LegacyOwnerEmail}')
                WHERE "OwnerId" IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "OwnerId",
                table: "Bookings",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_OwnerId",
                table: "Bookings",
                column: "OwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_Users_OwnerId",
                table: "Bookings",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_Users_OwnerId",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_OwnerId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Bookings");
        }
    }
}
