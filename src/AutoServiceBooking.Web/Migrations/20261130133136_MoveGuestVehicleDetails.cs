using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoServiceBooking.Web.Migrations
{
    /// <inheritdoc />
    public partial class MoveGuestVehicleDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""LOCK TABLE public."Bookings" IN ACCESS EXCLUSIVE MODE;""");

            migrationBuilder.CreateTable(
                name: "BookingGuestVehicles",
                columns: table => new
                {
                    BookingId = table.Column<int>(type: "integer", nullable: false),
                    Make = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Model = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    LicensePlate = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Mileage = table.Column<int>(type: "integer", nullable: false),
                    FuelType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingGuestVehicles", x => x.BookingId);
                    table.ForeignKey(
                        name: "FK_BookingGuestVehicles_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM "Bookings"
                        WHERE num_nonnulls("GuestVehicleMake", "GuestVehicleModel", "GuestVehicleYear",
                            "GuestVehicleLicensePlate", "GuestVehicleMileage", "GuestVehicleFuelType")
                            <> CASE WHEN "VehicleId" IS NULL THEN 6 ELSE 0 END
                    ) THEN
                        RAISE EXCEPTION 'Existing bookings must have either a saved vehicle or complete guest vehicle details.';
                    END IF;
                END;
                $$;

                INSERT INTO "BookingGuestVehicles" ("BookingId", "Make", "Model", "Year", "LicensePlate", "Mileage", "FuelType")
                SELECT "Id", "GuestVehicleMake", "GuestVehicleModel", "GuestVehicleYear",
                    "GuestVehicleLicensePlate", "GuestVehicleMileage", "GuestVehicleFuelType"
                FROM "Bookings"
                WHERE "VehicleId" IS NULL;
                """);

            migrationBuilder.DropColumn(name: "GuestVehicleFuelType", table: "Bookings");
            migrationBuilder.DropColumn(name: "GuestVehicleLicensePlate", table: "Bookings");
            migrationBuilder.DropColumn(name: "GuestVehicleMake", table: "Bookings");
            migrationBuilder.DropColumn(name: "GuestVehicleMileage", table: "Bookings");
            migrationBuilder.DropColumn(name: "GuestVehicleModel", table: "Bookings");
            migrationBuilder.DropColumn(name: "GuestVehicleYear", table: "Bookings");

            // The two records of a guest booking are saved together in one transaction.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION public.check_booking_vehicle_source() RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                DECLARE
                    booking_ids integer[];
                BEGIN
                    IF TG_TABLE_NAME = 'Bookings' THEN
                        booking_ids := ARRAY[NEW."Id"];
                    ELSIF TG_OP = 'DELETE' THEN
                        booking_ids := ARRAY[OLD."BookingId"];
                    ELSIF TG_OP = 'UPDATE' THEN
                        booking_ids := ARRAY[OLD."BookingId", NEW."BookingId"];
                    ELSE
                        booking_ids := ARRAY[NEW."BookingId"];
                    END IF;

                    IF EXISTS (
                        SELECT 1 FROM public."Bookings" AS booking
                        LEFT JOIN public."BookingGuestVehicles" AS guest ON guest."BookingId" = booking."Id"
                        WHERE booking."Id" = ANY(booking_ids)
                            AND (booking."VehicleId" IS NULL) = (guest."BookingId" IS NULL)
                    ) THEN
                        RAISE EXCEPTION 'A booking must have exactly one vehicle source.'
                            USING ERRCODE = 'check_violation', CONSTRAINT = 'CK_Bookings_VehicleSource';
                    END IF;

                    RETURN NULL;
                END;
                $$;

                CREATE CONSTRAINT TRIGGER "CK_Bookings_VehicleSource"
                AFTER INSERT OR UPDATE OF "Id", "VehicleId" ON public."Bookings"
                DEFERRABLE INITIALLY DEFERRED FOR EACH ROW
                EXECUTE FUNCTION public.check_booking_vehicle_source();

                CREATE CONSTRAINT TRIGGER "CK_BookingGuestVehicles_VehicleSource"
                AFTER INSERT OR DELETE OR UPDATE OF "BookingId" ON public."BookingGuestVehicles"
                DEFERRABLE INITIALLY DEFERRED FOR EACH ROW
                EXECUTE FUNCTION public.check_booking_vehicle_source();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER "CK_Bookings_VehicleSource" ON public."Bookings";
                DROP TRIGGER "CK_BookingGuestVehicles_VehicleSource" ON public."BookingGuestVehicles";
                DROP FUNCTION public.check_booking_vehicle_source();
                """);

            migrationBuilder.AddColumn<string>(
                name: "GuestVehicleFuelType",
                table: "Bookings",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestVehicleLicensePlate",
                table: "Bookings",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestVehicleMake",
                table: "Bookings",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GuestVehicleMileage",
                table: "Bookings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestVehicleModel",
                table: "Bookings",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GuestVehicleYear",
                table: "Bookings",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "Bookings" AS booking
                SET "GuestVehicleMake" = guest."Make",
                    "GuestVehicleModel" = guest."Model",
                    "GuestVehicleYear" = guest."Year",
                    "GuestVehicleLicensePlate" = guest."LicensePlate",
                    "GuestVehicleMileage" = guest."Mileage",
                    "GuestVehicleFuelType" = guest."FuelType"
                FROM "BookingGuestVehicles" AS guest
                WHERE booking."Id" = guest."BookingId";
                """);

            migrationBuilder.DropTable(name: "BookingGuestVehicles");
        }
    }
}
