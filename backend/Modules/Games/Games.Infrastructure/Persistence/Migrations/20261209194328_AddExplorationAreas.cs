using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExplorationAreas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExplorationAreas",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Boundary_RadiusMeters = table.Column<int>(type: "integer", nullable: false),
                    Boundary_Center_Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Boundary_Center_Longitude = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExplorationAreas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlayerExplorations",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerExplorations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Discoveries",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DiscoveredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PlayerExplorationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Discoveries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Discoveries_PlayerExplorations_PlayerExplorationId",
                        column: x => x.PlayerExplorationId,
                        principalSchema: "games",
                        principalTable: "PlayerExplorations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Discoveries_PlayerExplorationId_ChallengeId",
                schema: "games",
                table: "Discoveries",
                columns: new[] { "PlayerExplorationId", "ChallengeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerExplorations_PlayerId",
                schema: "games",
                table: "PlayerExplorations",
                column: "PlayerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Discoveries",
                schema: "games");

            migrationBuilder.DropTable(
                name: "ExplorationAreas",
                schema: "games");

            migrationBuilder.DropTable(
                name: "PlayerExplorations",
                schema: "games");
        }
    }
}
