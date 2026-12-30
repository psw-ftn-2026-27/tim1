using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddedScratchRewardsAndCards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CouponCode",
                schema: "payment",
                table: "ShoppingCarts",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RecipientId",
                schema: "payment",
                table: "Coupons",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ScratchCards",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScratchDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RewardId = table.Column<Guid>(type: "uuid", nullable: false),
                    CouponId = table.Column<Guid>(type: "uuid", nullable: false),
                    PieceNumber = table.Column<int>(type: "integer", nullable: false),
                    ScratchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScratchCards", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScratchRewards",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Percent = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    GivenCount = table.Column<int>(type: "integer", nullable: false),
                    ScratchDate = table.Column<DateOnly>(type: "date", nullable: false),
                    WithdrawnOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScratchRewards", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScratchCards_RewardId_PieceNumber",
                schema: "payment",
                table: "ScratchCards",
                columns: new[] { "RewardId", "PieceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScratchCards_UserId_ScratchDate",
                schema: "payment",
                table: "ScratchCards",
                columns: new[] { "UserId", "ScratchDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScratchRewards_OwnerId",
                schema: "payment",
                table: "ScratchRewards",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_ScratchRewards_ProductId_ScratchDate",
                schema: "payment",
                table: "ScratchRewards",
                columns: new[] { "ProductId", "ScratchDate" },
                unique: true,
                filter: "\"WithdrawnOn\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScratchCards",
                schema: "payment");

            migrationBuilder.DropTable(
                name: "ScratchRewards",
                schema: "payment");

            migrationBuilder.DropColumn(
                name: "CouponCode",
                schema: "payment",
                table: "ShoppingCarts");

            migrationBuilder.DropColumn(
                name: "RecipientId",
                schema: "payment",
                table: "Coupons");
        }
    }
}
