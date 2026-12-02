using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoServiceBooking.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddMaterialSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Materials_MaterialCategoryId_Name",
                table: "Materials");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Materials",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Materials_MaterialCategoryId_Name",
                table: "Materials",
                columns: new[] { "MaterialCategoryId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "Materials" WHERE "IsDeleted") THEN
                        RAISE EXCEPTION 'Cannot downgrade the material schema while archived materials exist. The previous schema cannot preserve their archived state.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropIndex(
                name: "IX_Materials_MaterialCategoryId_Name",
                table: "Materials");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Materials");

            migrationBuilder.CreateIndex(
                name: "IX_Materials_MaterialCategoryId_Name",
                table: "Materials",
                columns: new[] { "MaterialCategoryId", "Name" },
                unique: true);
        }
    }
}
