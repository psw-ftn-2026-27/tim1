using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTourBookings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TourBookings",
                schema: "exploration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    TouristId = table.Column<Guid>(type: "uuid", nullable: false),
                    Departure = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Transport = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    People = table.Column<int>(type: "integer", nullable: false),
                    SessionStarted = table.Column<bool>(type: "boolean", nullable: false),
                    SuggestionDeclined = table.Column<bool>(type: "boolean", nullable: false),
                    Notices = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TourBookings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TourBookings_Departure",
                schema: "exploration",
                table: "TourBookings",
                column: "Departure");

            migrationBuilder.CreateIndex(
                name: "IX_TourBookings_TouristId_TourId",
                schema: "exploration",
                table: "TourBookings",
                columns: new[] { "TouristId", "TourId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TourBookings",
                schema: "exploration");
        }
    }
}
