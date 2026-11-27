using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheThroneOfGames.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DomainModel : Migration
    {
        // Escrita à mão: o EF propôs apagar e recriar as quatro tabelas, porque as classes mudaram de
        // nome. Esta versão renomeia e converte, sem apagar nenhum registro.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Purchase_GameEntity_GameId", table: "Purchase");
            migrationBuilder.DropForeignKey(name: "FK_Purchase_Usuario_UserId", table: "Purchase");

            UsuariosUp(migrationBuilder);
            JogosUp(migrationBuilder);
            PromocoesUp(migrationBuilder);
            ItensDaBibliotecaUp(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_ItensDaBiblioteca_Jogos_JogoId", table: "ItensDaBiblioteca");
            migrationBuilder.DropForeignKey(name: "FK_ItensDaBiblioteca_Usuarios_UsuarioId", table: "ItensDaBiblioteca");

            ItensDaBibliotecaDown(migrationBuilder);
            PromocoesDown(migrationBuilder);
            JogosDown(migrationBuilder);
            UsuariosDown(migrationBuilder);

            migrationBuilder.AddForeignKey(name: "FK_Purchase_GameEntity_GameId", table: "Purchase", column: "GameId",
                principalTable: "GameEntity", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_Purchase_Usuario_UserId", table: "Purchase", column: "UserId",
                principalTable: "Usuario", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
        }

        private static void UsuariosUp(MigrationBuilder m)
        {
            m.DropPrimaryKey(name: "PK_Usuario", table: "Usuario");
            m.RenameTable(name: "Usuario", newName: "Usuarios");
            m.RenameColumn(name: "Name", table: "Usuarios", newName: "Nome");
            m.RenameColumn(name: "PasswordHash", table: "Usuarios", newName: "SenhaHash");
            m.RenameColumn(name: "Role", table: "Usuarios", newName: "Perfil");
            m.RenameColumn(name: "IsActive", table: "Usuarios", newName: "Ativo");
            m.RenameColumn(name: "ActiveToken", table: "Usuarios", newName: "TokenDeAtivacao");
            m.RenameIndex(name: "IX_Usuario_Email", table: "Usuarios", newName: "IX_Usuarios_Email");
            m.AddPrimaryKey(name: "PK_Usuarios", table: "Usuarios", column: "Id");
        }

        private static void JogosUp(MigrationBuilder m)
        {
            m.DropPrimaryKey(name: "PK_GameEntity", table: "GameEntity");
            m.RenameTable(name: "GameEntity", newName: "Jogos");
            m.RenameColumn(name: "Name", table: "Jogos", newName: "Nome");
            m.RenameColumn(name: "Genre", table: "Jogos", newName: "Genero");
            m.RenameColumn(name: "Price", table: "Jogos", newName: "Preco");
            m.RenameColumn(name: "Description", table: "Jogos", newName: "Descricao");
            m.RenameColumn(name: "IsAvailable", table: "Jogos", newName: "Disponivel");
            m.RenameColumn(name: "CreatedAt", table: "Jogos", newName: "CriadoEm");
            m.RenameColumn(name: "UpdatedAt", table: "Jogos", newName: "AtualizadoEm");
            m.AddColumn<string>(name: "Fornecedor", table: "Jogos", type: "nvarchar(100)", maxLength: 100,
                nullable: true);
            m.AddPrimaryKey(name: "PK_Jogos", table: "Jogos", column: "Id");

            // Preço negativo era aceito pela API (F11). O jogo fica de fora do catálogo até ser revisto.
            m.Sql("UPDATE [Jogos] SET [Preco] = 0, [Disponivel] = 0 WHERE [Preco] < 0;");

            // O nome passa a ser único (R8). Repetidos são mantidos e marcados no próprio nome.
            m.Sql("""
                WITH repetidos AS (
                    SELECT [Id], [Nome], ROW_NUMBER() OVER (PARTITION BY [Nome] ORDER BY [CriadoEm], [Id]) AS ordem
                    FROM [Jogos])
                UPDATE repetidos
                SET [Nome] = CONCAT(LEFT([Nome], 79), N' (repetido ', LEFT(CONVERT(nvarchar(36), [Id]), 8), N')')
                WHERE ordem > 1;
                """);
            m.CreateIndex(name: "IX_Jogos_Nome", table: "Jogos", column: "Nome", unique: true);
        }

        private static void PromocoesUp(MigrationBuilder m)
        {
            m.DropPrimaryKey(name: "PK_Promotion", table: "Promotion");
            m.RenameTable(name: "Promotion", newName: "Promocoes");
            m.RenameColumn(name: "Title", table: "Promocoes", newName: "Titulo");
            m.RenameColumn(name: "Description", table: "Promocoes", newName: "Descricao");
            m.RenameColumn(name: "GameIds", table: "Promocoes", newName: "JogoIds");

            m.AddColumn<int>(name: "Desconto", table: "Promocoes", type: "int", nullable: false, defaultValue: 0);
            m.AddColumn<DateTimeOffset>(name: "InicioEm", table: "Promocoes", type: "datetimeoffset",
                nullable: false, defaultValue: DateTimeOffset.MinValue);
            m.AddColumn<DateTimeOffset>(name: "FimEm", table: "Promocoes", type: "datetimeoffset",
                nullable: false, defaultValue: DateTimeOffset.MinValue);
            m.AddColumn<DateTimeOffset>(name: "EncerradaEm", table: "Promocoes", type: "datetimeoffset",
                nullable: true);
            m.AddColumn<string>(name: "Categorias", table: "Promocoes", type: "nvarchar(max)",
                nullable: false, defaultValue: "[]");
            m.AddColumn<string>(name: "Fornecedores", table: "Promocoes", type: "nvarchar(max)",
                nullable: false, defaultValue: "[]");

            // Desconto era fração (0,15) e passa a percentual inteiro (15). Valores fora de 1 a 90,
            // aceitos pela F11, são ajustados e a promoção fica encerrada. A data de início não
            // existia: as antigas valem desde sempre até a validade gravada.
            m.Sql("""
                UPDATE [Promocoes] SET
                    [Desconto] = CASE
                        WHEN ROUND([Discount] * 100, 0) < 1 THEN 1
                        WHEN ROUND([Discount] * 100, 0) > 90 THEN 90
                        ELSE ROUND([Discount] * 100, 0) END,
                    [FimEm] = CASE
                        WHEN [ValidUntil] < '0001-01-02' THEN TODATETIMEOFFSET(CAST('0001-01-02' AS datetime2), 0)
                        ELSE TODATETIMEOFFSET([ValidUntil], 0) END,
                    [EncerradaEm] = CASE
                        WHEN ROUND([Discount] * 100, 0) BETWEEN 1 AND 90 THEN NULL
                        ELSE TODATETIMEOFFSET(SYSUTCDATETIME(), 0) END;
                """);
            m.DropColumn(name: "Discount", table: "Promocoes");
            m.DropColumn(name: "ValidUntil", table: "Promocoes");

            m.Sql("UPDATE [Promocoes] SET [Titulo] = N'Promoção sem título' WHERE LTRIM(RTRIM([Titulo])) = N'';");
            m.Sql("UPDATE [Promocoes] SET [Titulo] = LEFT([Titulo], 100) WHERE LEN([Titulo]) > 100;");
            m.AlterColumn<string>(name: "Titulo", table: "Promocoes", type: "nvarchar(100)", maxLength: 100,
                nullable: false, oldClrType: typeof(string), oldType: "nvarchar(max)");
            m.AlterColumn<string>(name: "Descricao", table: "Promocoes", type: "nvarchar(max)", nullable: true,
                oldClrType: typeof(string), oldType: "nvarchar(max)");
            m.AddPrimaryKey(name: "PK_Promocoes", table: "Promocoes", column: "Id");
        }

        private static void ItensDaBibliotecaUp(MigrationBuilder m)
        {
            m.DropIndex(name: "IX_Purchase_GameId", table: "Purchase");
            m.DropIndex(name: "IX_Purchase_UserId", table: "Purchase");
            m.DropPrimaryKey(name: "PK_Purchase", table: "Purchase");
            m.RenameTable(name: "Purchase", newName: "ItensDaBiblioteca");
            m.RenameColumn(name: "UserId", table: "ItensDaBiblioteca", newName: "UsuarioId");
            m.RenameColumn(name: "GameId", table: "ItensDaBiblioteca", newName: "JogoId");
            m.RenameColumn(name: "TotalPrice", table: "ItensDaBiblioteca", newName: "PrecoPago");
            m.RenameColumn(name: "PurchaseDate", table: "ItensDaBiblioteca", newName: "AdquiridoEm");
            m.AddColumn<Guid>(name: "PromocaoId", table: "ItensDaBiblioteca", type: "uniqueidentifier",
                nullable: true);

            // Colunas de pedido e pagamento, fora da Fase 1 (R3) e nunca preenchidas pela API.
            foreach (var coluna in new[] { "Status", "PaymentMethod", "CancellationReason", "CompletedAt", "CancelledAt" })
                m.DropColumn(name: coluna, table: "ItensDaBiblioteca");

            m.AddPrimaryKey(name: "PK_ItensDaBiblioteca", table: "ItensDaBiblioteca", column: "Id");
            m.CreateIndex(name: "IX_ItensDaBiblioteca_JogoId", table: "ItensDaBiblioteca", column: "JogoId");
            // Falha se houver o mesmo jogo duas vezes para um usuário: nada é apagado automaticamente.
            m.CreateIndex(name: "IX_ItensDaBiblioteca_UsuarioId_JogoId", table: "ItensDaBiblioteca",
                columns: new[] { "UsuarioId", "JogoId" }, unique: true);
            m.AddForeignKey(name: "FK_ItensDaBiblioteca_Jogos_JogoId", table: "ItensDaBiblioteca", column: "JogoId",
                principalTable: "Jogos", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            m.AddForeignKey(name: "FK_ItensDaBiblioteca_Usuarios_UsuarioId", table: "ItensDaBiblioteca",
                column: "UsuarioId", principalTable: "Usuarios", principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        private static void ItensDaBibliotecaDown(MigrationBuilder m)
        {
            m.DropIndex(name: "IX_ItensDaBiblioteca_UsuarioId_JogoId", table: "ItensDaBiblioteca");
            m.DropIndex(name: "IX_ItensDaBiblioteca_JogoId", table: "ItensDaBiblioteca");
            m.DropPrimaryKey(name: "PK_ItensDaBiblioteca", table: "ItensDaBiblioteca");
            m.DropColumn(name: "PromocaoId", table: "ItensDaBiblioteca");
            m.RenameColumn(name: "UsuarioId", table: "ItensDaBiblioteca", newName: "UserId");
            m.RenameColumn(name: "JogoId", table: "ItensDaBiblioteca", newName: "GameId");
            m.RenameColumn(name: "PrecoPago", table: "ItensDaBiblioteca", newName: "TotalPrice");
            m.RenameColumn(name: "AdquiridoEm", table: "ItensDaBiblioteca", newName: "PurchaseDate");
            m.RenameTable(name: "ItensDaBiblioteca", newName: "Purchase");
            m.AddColumn<string>(name: "Status", table: "Purchase", type: "nvarchar(max)", nullable: false,
                defaultValue: "");
            m.AddColumn<string>(name: "PaymentMethod", table: "Purchase", type: "nvarchar(max)", nullable: true);
            m.AddColumn<string>(name: "CancellationReason", table: "Purchase", type: "nvarchar(max)", nullable: true);
            m.AddColumn<DateTime>(name: "CompletedAt", table: "Purchase", type: "datetime2", nullable: true);
            m.AddColumn<DateTime>(name: "CancelledAt", table: "Purchase", type: "datetime2", nullable: true);
            m.AddPrimaryKey(name: "PK_Purchase", table: "Purchase", column: "Id");
            m.CreateIndex(name: "IX_Purchase_GameId", table: "Purchase", column: "GameId");
            m.CreateIndex(name: "IX_Purchase_UserId", table: "Purchase", column: "UserId");
        }

        private static void PromocoesDown(MigrationBuilder m)
        {
            m.DropPrimaryKey(name: "PK_Promocoes", table: "Promocoes");
            m.AddColumn<decimal>(name: "Discount", table: "Promocoes", type: "decimal(18,2)", precision: 18,
                scale: 2, nullable: false, defaultValue: 0m);
            m.AddColumn<DateTime>(name: "ValidUntil", table: "Promocoes", type: "datetime2", nullable: false,
                defaultValue: DateTime.MinValue);
            m.Sql("UPDATE [Promocoes] SET [Discount] = [Desconto] / 100.0, [ValidUntil] = CAST([FimEm] AS datetime2);");
            foreach (var coluna in new[] { "Desconto", "InicioEm", "FimEm", "EncerradaEm", "Categorias", "Fornecedores" })
                m.DropColumn(name: coluna, table: "Promocoes");

            m.Sql("UPDATE [Promocoes] SET [Descricao] = N'' WHERE [Descricao] IS NULL;");
            m.AlterColumn<string>(name: "Descricao", table: "Promocoes", type: "nvarchar(max)", nullable: false,
                oldClrType: typeof(string), oldType: "nvarchar(max)", oldNullable: true);
            m.AlterColumn<string>(name: "Titulo", table: "Promocoes", type: "nvarchar(max)", nullable: false,
                oldClrType: typeof(string), oldType: "nvarchar(100)", oldMaxLength: 100);
            m.RenameColumn(name: "Titulo", table: "Promocoes", newName: "Title");
            m.RenameColumn(name: "Descricao", table: "Promocoes", newName: "Description");
            m.RenameColumn(name: "JogoIds", table: "Promocoes", newName: "GameIds");
            m.RenameTable(name: "Promocoes", newName: "Promotion");
            m.AddPrimaryKey(name: "PK_Promotion", table: "Promotion", column: "Id");
        }

        private static void JogosDown(MigrationBuilder m)
        {
            m.DropIndex(name: "IX_Jogos_Nome", table: "Jogos");
            m.DropPrimaryKey(name: "PK_Jogos", table: "Jogos");
            m.DropColumn(name: "Fornecedor", table: "Jogos");
            m.RenameColumn(name: "Nome", table: "Jogos", newName: "Name");
            m.RenameColumn(name: "Genero", table: "Jogos", newName: "Genre");
            m.RenameColumn(name: "Preco", table: "Jogos", newName: "Price");
            m.RenameColumn(name: "Descricao", table: "Jogos", newName: "Description");
            m.RenameColumn(name: "Disponivel", table: "Jogos", newName: "IsAvailable");
            m.RenameColumn(name: "CriadoEm", table: "Jogos", newName: "CreatedAt");
            m.RenameColumn(name: "AtualizadoEm", table: "Jogos", newName: "UpdatedAt");
            m.RenameTable(name: "Jogos", newName: "GameEntity");
            m.AddPrimaryKey(name: "PK_GameEntity", table: "GameEntity", column: "Id");
        }

        private static void UsuariosDown(MigrationBuilder m)
        {
            m.DropPrimaryKey(name: "PK_Usuarios", table: "Usuarios");
            m.RenameIndex(name: "IX_Usuarios_Email", table: "Usuarios", newName: "IX_Usuario_Email");
            m.RenameColumn(name: "Nome", table: "Usuarios", newName: "Name");
            m.RenameColumn(name: "SenhaHash", table: "Usuarios", newName: "PasswordHash");
            m.RenameColumn(name: "Perfil", table: "Usuarios", newName: "Role");
            m.RenameColumn(name: "Ativo", table: "Usuarios", newName: "IsActive");
            m.RenameColumn(name: "TokenDeAtivacao", table: "Usuarios", newName: "ActiveToken");
            m.RenameTable(name: "Usuarios", newName: "Usuario");
            m.AddPrimaryKey(name: "PK_Usuario", table: "Usuario", column: "Id");
        }
    }
}
