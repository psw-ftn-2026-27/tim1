using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSocialChallengeExecutions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SocialChallengeExecutions",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocialChallengeExecutions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SocialChallengeParticipants",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PresenceConfirmedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocialChallengeParticipants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SocialChallengeParticipants_SocialChallengeExecutions_Execu~",
                        column: x => x.ExecutionId,
                        principalSchema: "games",
                        principalTable: "SocialChallengeExecutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SocialChallengeExecutions_ChallengeId_Status",
                schema: "games",
                table: "SocialChallengeExecutions",
                columns: new[] { "ChallengeId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SocialChallengeParticipants_ExecutionId_PlayerId",
                schema: "games",
                table: "SocialChallengeParticipants",
                columns: new[] { "ExecutionId", "PlayerId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SocialChallengeParticipants",
                schema: "games");

            migrationBuilder.DropTable(
                name: "SocialChallengeExecutions",
                schema: "games");
        }
    }
}
