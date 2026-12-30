using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGastroChallengeEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "UploadedBy",
                schema: "games",
                table: "Images",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "GastroChallengeEntries",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImageId = table.Column<Guid>(type: "uuid", nullable: false),
                    GastroChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Dish_Description = table.Column<string>(type: "text", nullable: false),
                    Dish_Name = table.Column<string>(type: "text", nullable: false),
                    Dish_Price = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GastroChallengeEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GastroChallengeEntries_GastroChallenges_GastroChallengeId",
                        column: x => x.GastroChallengeId,
                        principalSchema: "games",
                        principalTable: "GastroChallenges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GastroChallengeEntries_GastroChallengeId_VenueId",
                schema: "games",
                table: "GastroChallengeEntries",
                columns: new[] { "GastroChallengeId", "VenueId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GastroChallengeEntries",
                schema: "games");

            migrationBuilder.DropColumn(
                name: "UploadedBy",
                schema: "games",
                table: "Images");
        }
    }
}
