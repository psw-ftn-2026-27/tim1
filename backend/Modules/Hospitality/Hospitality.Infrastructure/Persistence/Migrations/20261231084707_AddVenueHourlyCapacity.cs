using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospitality.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVenueHourlyCapacity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HourlyCapacity",
                schema: "hospitality",
                table: "Venues",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HourlyCapacity",
                schema: "hospitality",
                table: "Venues");
        }
    }
}
