using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSecretRestaurant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FoodPlaces",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DishName = table.Column<string>(type: "text", nullable: false),
                    DishDescription = table.Column<string>(type: "text", nullable: false),
                    PhotoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Labels = table.Column<string[]>(type: "text[]", nullable: false),
                    Location_Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Location_Longitude = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FoodPlaces", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GuessingRounds",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DirectionsCount = table.Column<int>(type: "integer", nullable: false),
                    Arrival_ArrivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Arrival_DistanceMeters = table.Column<double>(type: "double precision", nullable: true),
                    Secret_FoodPlaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Secret_Frame = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuessingRounds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Guesses",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    FoodPlaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    GuessingRoundId = table.Column<Guid>(type: "uuid", nullable: false),
                    Hint_Ring = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Hint_SharedLabelCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guesses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Guesses_GuessingRounds_GuessingRoundId",
                        column: x => x.GuessingRoundId,
                        principalSchema: "games",
                        principalTable: "GuessingRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Guesses_GuessingRoundId_Number",
                schema: "games",
                table: "Guesses",
                columns: new[] { "GuessingRoundId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuessingRounds_PlayerId_Date",
                schema: "games",
                table: "GuessingRounds",
                columns: new[] { "PlayerId", "Date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FoodPlaces",
                schema: "games");

            migrationBuilder.DropTable(
                name: "Guesses",
                schema: "games");

            migrationBuilder.DropTable(
                name: "GuessingRounds",
                schema: "games");
        }
    }
}
