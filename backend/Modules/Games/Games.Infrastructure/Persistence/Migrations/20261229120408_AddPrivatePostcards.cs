using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPrivatePostcards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PostcardOwnerId",
                schema: "games",
                table: "Images",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Postcards",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourName = table.Column<string>(type: "text", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PhotoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Crop_HorizontalOffset = table.Column<double>(type: "double precision", nullable: false),
                    Crop_VerticalOffset = table.Column<double>(type: "double precision", nullable: false),
                    Crop_Zoom = table.Column<double>(type: "double precision", nullable: false),
                    Message_Text = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Postcards", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Postcards_OwnerId_CompletedAt_Id",
                schema: "games",
                table: "Postcards",
                columns: new[] { "OwnerId", "CompletedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Postcards_SessionId",
                schema: "games",
                table: "Postcards",
                column: "SessionId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Postcards",
                schema: "games");

            migrationBuilder.DropColumn(
                name: "PostcardOwnerId",
                schema: "games",
                table: "Images");
        }
    }
}
