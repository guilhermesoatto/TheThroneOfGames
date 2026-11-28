using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using TheThroneOfGames.API.Models.DTO;

namespace TheThroneOfGames.API.Swagger;

/// <summary>
/// Preenche o corpo que aparece no "Try it out". Os exemplos de cadastro e de login usam a mesma
/// conta, para a jornada funcionar sem digitação. São valores de demonstração, não credenciais.
/// </summary>
public sealed class FiltroDeExemplos(TimeProvider relogio) : ISchemaFilter
{
    private const string Email = "ana@fcg.local";
    private const string SenhaDeDemonstracao = "Exemplo@2026";

    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        var exemplo = Exemplo(context.Type);
        if (exemplo is not null)
            schema.Example = exemplo;
    }

    private OpenApiObject? Exemplo(Type tipo)
    {
        if (tipo == typeof(PreRegisterRequest))
            return new()
            {
                ["name"] = Texto("Ana Souza"),
                ["email"] = Texto(Email),
                ["password"] = Texto(SenhaDeDemonstracao)
            };

        if (tipo == typeof(LoginRequest))
            return new() { ["email"] = Texto(Email), ["password"] = Texto(SenhaDeDemonstracao) };

        if (tipo == typeof(ProfileUpdateRequest))
            return new() { ["name"] = Texto("Ana Souza Lima"), ["email"] = Texto(Email) };

        if (tipo == typeof(UserRoleRequest))
            return new() { ["role"] = Texto("Admin") };

        if (tipo == typeof(AdminCreateUserRequest))
            return new()
            {
                ["name"] = Texto("Bruno Lima"),
                ["email"] = Texto("bruno@fcg.local"),
                ["password"] = Texto(SenhaDeDemonstracao),
                ["role"] = Texto("User")
            };

        if (tipo == typeof(GameRequest))
            return new()
            {
                ["name"] = Texto("Crônicas do Trono"),
                ["genre"] = Texto("RPG"),
                ["price"] = new OpenApiDouble(199.90),
                ["supplier"] = Texto("Estúdio Norte"),
                ["description"] = Texto("RPG de mundo aberto.")
            };

        if (tipo == typeof(PromotionRequest))
        {
            // Datas relativas a hoje: a promoção do exemplo já nasce vigente.
            var hoje = relogio.GetUtcNow().UtcDateTime.Date;
            return new()
            {
                ["title"] = Texto("Semana do RPG"),
                ["description"] = Texto("Desconto em todos os jogos de RPG."),
                ["discountPercent"] = new OpenApiInteger(20),
                ["startsAt"] = Texto(Instante(hoje)),
                ["endsAt"] = Texto(Instante(hoje.AddDays(7))),
                ["categories"] = new OpenApiArray { Texto("RPG") },
                ["suppliers"] = new OpenApiArray(),
                ["gameIds"] = new OpenApiArray()
            };
        }

        return null;
    }

    private static OpenApiString Texto(string valor) => new(valor);

    private static string Instante(DateTime data) => $"{data:yyyy-MM-dd}T00:00:00Z";
}
