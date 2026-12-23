using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestPreparation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "QuestId",
                schema: "games",
                table: "Quizzes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "QuestId",
                schema: "games",
                table: "Images",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Quests",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    QuizId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReturnReason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Quests_Quizzes_QuizId",
                        column: x => x.QuizId,
                        principalSchema: "games",
                        principalTable: "Quizzes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuestLocationChallenges",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Task = table.Column<string>(type: "text", nullable: false),
                    TextClue = table.Column<string>(type: "text", nullable: true),
                    PhotoId = table.Column<Guid>(type: "uuid", nullable: true),
                    HiddenLocation_Latitude = table.Column<double>(type: "double precision", nullable: false),
                    HiddenLocation_Longitude = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestLocationChallenges", x => x.Id);
                    table.UniqueConstraint("AK_QuestLocationChallenges_QuestId_Id", x => new { x.QuestId, x.Id });
                    table.ForeignKey(
                        name: "FK_QuestLocationChallenges_Quests_QuestId",
                        column: x => x.QuestId,
                        principalSchema: "games",
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuestSteps",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    QuestId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestSteps_QuestLocationChallenges_QuestId_ChallengeId",
                        columns: x => new { x.QuestId, x.ChallengeId },
                        principalSchema: "games",
                        principalTable: "QuestLocationChallenges",
                        principalColumns: new[] { "QuestId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuestSteps_Quests_QuestId",
                        column: x => x.QuestId,
                        principalSchema: "games",
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestLocationChallenges_QuestId",
                schema: "games",
                table: "QuestLocationChallenges",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_Quests_AuthorId",
                schema: "games",
                table: "Quests",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_Quests_QuizId",
                schema: "games",
                table: "Quests",
                column: "QuizId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuestSteps_ChallengeId",
                schema: "games",
                table: "QuestSteps",
                column: "ChallengeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuestSteps_QuestId_ChallengeId",
                schema: "games",
                table: "QuestSteps",
                columns: new[] { "QuestId", "ChallengeId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestSteps",
                schema: "games");

            migrationBuilder.DropTable(
                name: "QuestLocationChallenges",
                schema: "games");

            migrationBuilder.DropTable(
                name: "Quests",
                schema: "games");

            migrationBuilder.DropColumn(
                name: "QuestId",
                schema: "games",
                table: "Quizzes");

            migrationBuilder.DropColumn(
                name: "QuestId",
                schema: "games",
                table: "Images");
        }
    }
}
