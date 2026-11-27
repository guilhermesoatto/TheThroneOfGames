using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheThroneOfGames.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestrictGameDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Purchase_GameEntity_GameId",
                table: "Purchase");

            migrationBuilder.AddForeignKey(
                name: "FK_Purchase_GameEntity_GameId",
                table: "Purchase",
                column: "GameId",
                principalTable: "GameEntity",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Purchase_GameEntity_GameId",
                table: "Purchase");

            migrationBuilder.AddForeignKey(
                name: "FK_Purchase_GameEntity_GameId",
                table: "Purchase",
                column: "GameId",
                principalTable: "GameEntity",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
