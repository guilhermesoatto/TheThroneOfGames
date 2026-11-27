using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheThroneOfGames.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ActivationTokenSingleUse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ActiveToken",
                table: "Usuario",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            // Contas já ativas consumiram o token: ele deixa de existir (regra R9).
            migrationBuilder.Sql("UPDATE [Usuario] SET [ActiveToken] = NULL WHERE [IsActive] = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ActiveToken",
                table: "Usuario",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);
        }
    }
}
