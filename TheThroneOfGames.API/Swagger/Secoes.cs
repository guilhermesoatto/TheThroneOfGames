using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TheThroneOfGames.API.Swagger;

/// <summary>Nomes das seções do Swagger.</summary>
public static class Secoes
{
    public const string Conta = "Conta";
    public const string Catalogo = "Catálogo";
    public const string Biblioteca = "Biblioteca";
    public const string AdminJogos = "Admin: jogos";
    public const string AdminPromocoes = "Admin: promoções";
    public const string AdminUsuarios = "Admin: usuários";
}

/// <summary>Declara as seções na ordem em que a API costuma ser usada.</summary>
public sealed class FiltroDeSecoes : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context) =>
        swaggerDoc.Tags =
        [
            new() { Name = Secoes.Conta, Description = "Cadastro, ativação, login e perfil." },
            new() { Name = Secoes.Catalogo, Description = "Jogos disponíveis, com o preço vigente." },
            new() { Name = Secoes.Biblioteca, Description = "Aquisição e consulta dos meus jogos." },
            new() { Name = Secoes.AdminJogos, Description = "Somente administradores." },
            new() { Name = Secoes.AdminPromocoes, Description = "Somente administradores." },
            new() { Name = Secoes.AdminUsuarios, Description = "Somente administradores." }
        ];
}
