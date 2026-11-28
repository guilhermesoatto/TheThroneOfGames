using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TheThroneOfGames.API.Swagger;

/// <summary>
/// Anuncia os tipos de conteúdo que a API devolve: JSON no sucesso e problem+json no erro. Sem isso,
/// o Swagger lista os formatos que o ASP.NET aceitaria e começa por text/plain.
/// </summary>
public sealed class FiltroDeRespostas : IOperationFilter
{
    private const string Json = "application/json";
    private const string ProblemJson = "application/problem+json";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        foreach (var (status, resposta) in operation.Responses)
        {
            if (int.TryParse(status, out var codigo) && codigo >= 400)
            {
                resposta.Content = new Dictionary<string, OpenApiMediaType>
                {
                    [ProblemJson] = new()
                    {
                        Schema = context.SchemaGenerator.GenerateSchema(typeof(ProblemDetails),
                            context.SchemaRepository)
                    }
                };
            }
            else if (resposta.Content.TryGetValue(Json, out var corpo))
            {
                resposta.Content = new Dictionary<string, OpenApiMediaType> { [Json] = corpo };
            }
        }
    }
}

/// <summary>Descreve os campos que a API acrescenta ao problem+json.</summary>
public sealed class FiltroDoProblema : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(ProblemDetails))
            return;

        schema.Properties["code"] = Texto("Código da regra de negócio que recusou o pedido.");
        schema.Properties["correlationId"] = Texto("Identifica a requisição nos logs.");
        schema.Properties["traceId"] = Texto("Identifica o rastreamento da requisição.");
        schema.AdditionalProperties = null;
        schema.AdditionalPropertiesAllowed = false;
    }

    private static OpenApiSchema Texto(string descricao) =>
        new() { Type = "string", Nullable = true, Description = descricao };
}
