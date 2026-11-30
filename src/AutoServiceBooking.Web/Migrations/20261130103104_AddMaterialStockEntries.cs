using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoServiceBooking.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddMaterialStockEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaterialStockEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterialId = table.Column<int>(type: "integer", nullable: false),
                    AdministratorId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Note = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaterialStockEntries", x => x.Id);
                    table.CheckConstraint("CK_MaterialStockEntries_Operation", "\"Quantity\" <> 'NaN'::numeric\r\nAND ((\"Type\" = 'Receipt' AND \"Quantity\" > 0)\r\nOR (\"Type\" = 'Adjustment' AND \"Note\" IS NOT NULL AND length(btrim(\"Note\")) > 0))");
                    table.ForeignKey(
                        name: "FK_MaterialStockEntries_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaterialStockEntries_Users_AdministratorId",
                        column: x => x.AdministratorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaterialStockEntries_AdministratorId",
                table: "MaterialStockEntries",
                column: "AdministratorId");

            migrationBuilder.CreateIndex(
                name: "IX_MaterialStockEntries_MaterialId_CreatedAt",
                table: "MaterialStockEntries",
                columns: new[] { "MaterialId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaterialStockEntries");
        }
    }
}
