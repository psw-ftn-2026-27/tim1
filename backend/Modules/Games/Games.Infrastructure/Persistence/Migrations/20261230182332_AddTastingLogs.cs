using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTastingLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TastingLogs",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExplorerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TastingLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Comparisons",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FirstEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    SecondEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    WinnerEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    ChosenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TastingLogId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comparisons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Comparisons_TastingLogs_TastingLogId",
                        column: x => x.TastingLogId,
                        principalSchema: "games",
                        principalTable: "TastingLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Tastings",
                schema: "games",
                columns: table => new
                {
                    EntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    TastingLogId = table.Column<Guid>(type: "uuid", nullable: false),
                    TastedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tastings", x => new { x.TastingLogId, x.EntryId });
                    table.ForeignKey(
                        name: "FK_Tastings_TastingLogs_TastingLogId",
                        column: x => x.TastingLogId,
                        principalSchema: "games",
                        principalTable: "TastingLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Comparisons_TastingLogId",
                schema: "games",
                table: "Comparisons",
                column: "TastingLogId");

            migrationBuilder.CreateIndex(
                name: "IX_TastingLogs_ChallengeId_ExplorerId",
                schema: "games",
                table: "TastingLogs",
                columns: new[] { "ChallengeId", "ExplorerId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Comparisons",
                schema: "games");

            migrationBuilder.DropTable(
                name: "Tastings",
                schema: "games");

            migrationBuilder.DropTable(
                name: "TastingLogs",
                schema: "games");
        }
    }
}
