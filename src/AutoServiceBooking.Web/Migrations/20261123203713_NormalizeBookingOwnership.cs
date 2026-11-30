using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoServiceBooking.Web.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeBookingOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                LOCK TABLE "Vehicles", "Bookings" IN ACCESS EXCLUSIVE MODE;

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM "Bookings" AS booking
                        LEFT JOIN "Vehicles" AS vehicle ON vehicle."Id" = booking."VehicleId"
                        WHERE booking."ClientUserId" IS DISTINCT FROM vehicle."ClientUserId"
                    ) THEN
                        RAISE EXCEPTION 'Booking owners must match vehicle owners before normalizing bookings.';
                    END IF;
                END;
                $$;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_Users_ClientUserId",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_ClientUserId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ClientUserId",
                table: "Bookings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ClientUserId",
                table: "Bookings",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Bookings" AS booking
                SET "ClientUserId" = vehicle."ClientUserId"
                FROM "Vehicles" AS vehicle
                WHERE booking."VehicleId" = vehicle."Id";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ClientUserId",
                table: "Bookings",
                column: "ClientUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_Users_ClientUserId",
                table: "Bookings",
                column: "ClientUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
