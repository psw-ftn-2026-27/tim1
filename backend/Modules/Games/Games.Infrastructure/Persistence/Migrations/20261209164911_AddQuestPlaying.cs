using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestPlaying : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuestAttempts",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AbandonedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FirstUnsolvedStepId = table.Column<Guid>(type: "uuid", nullable: true),
                    QuizExperiencePoints = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestAttempts_Quests_QuestId",
                        column: x => x.QuestId,
                        principalSchema: "games",
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuestAttemptAnswers",
                schema: "games",
                columns: table => new
                {
                    QuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestAttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    AnswerIndex = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    AnsweredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestAttemptAnswers", x => new { x.QuestAttemptId, x.QuestionId });
                    table.ForeignKey(
                        name: "FK_QuestAttemptAnswers_QuestAttempts_QuestAttemptId",
                        column: x => x.QuestAttemptId,
                        principalSchema: "games",
                        principalTable: "QuestAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuestAttemptSteps",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestAttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ContentId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnlockedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestAttemptSteps", x => new { x.QuestAttemptId, x.Id });
                    table.ForeignKey(
                        name: "FK_QuestAttemptSteps_QuestAttempts_QuestAttemptId",
                        column: x => x.QuestAttemptId,
                        principalSchema: "games",
                        principalTable: "QuestAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestAttempts_QuestId_PlayerId",
                schema: "games",
                table: "QuestAttempts",
                columns: new[] { "QuestId", "PlayerId" },
                unique: true,
                filter: "\"Status\" = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_QuestAttempts_QuestId_PlayerId_StartedAt",
                schema: "games",
                table: "QuestAttempts",
                columns: new[] { "QuestId", "PlayerId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_QuestAttemptSteps_QuestAttemptId_Position",
                schema: "games",
                table: "QuestAttemptSteps",
                columns: new[] { "QuestAttemptId", "Position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestAttemptAnswers",
                schema: "games");

            migrationBuilder.DropTable(
                name: "QuestAttemptSteps",
                schema: "games");

            migrationBuilder.DropTable(
                name: "QuestAttempts",
                schema: "games");
        }
    }
}
