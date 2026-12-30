using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTourRewardsAndFrames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FrameCollections",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FrameCollections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlayerProgresses",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerProgresses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TourFrames",
                schema: "games",
                columns: table => new
                {
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    FrameCollectionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TourFrames", x => new { x.FrameCollectionId, x.TourId });
                    table.ForeignKey(
                        name: "FK_TourFrames_FrameCollections_FrameCollectionId",
                        column: x => x.FrameCollectionId,
                        principalSchema: "games",
                        principalTable: "FrameCollections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TourRewards",
                schema: "games",
                columns: table => new
                {
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerProgressId = table.Column<Guid>(type: "uuid", nullable: false),
                    FirstCompletedSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExperiencePointsAwarded = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TourRewards", x => new { x.PlayerProgressId, x.TourId });
                    table.ForeignKey(
                        name: "FK_TourRewards_PlayerProgresses_PlayerProgressId",
                        column: x => x.PlayerProgressId,
                        principalSchema: "games",
                        principalTable: "PlayerProgresses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FrameCollections_PlayerId",
                schema: "games",
                table: "FrameCollections",
                column: "PlayerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerProgresses_PlayerId",
                schema: "games",
                table: "PlayerProgresses",
                column: "PlayerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TourFrames",
                schema: "games");

            migrationBuilder.DropTable(
                name: "TourRewards",
                schema: "games");

            migrationBuilder.DropTable(
                name: "FrameCollections",
                schema: "games");

            migrationBuilder.DropTable(
                name: "PlayerProgresses",
                schema: "games");
        }
    }
}
