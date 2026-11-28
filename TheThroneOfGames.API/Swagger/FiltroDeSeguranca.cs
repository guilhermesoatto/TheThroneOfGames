using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TheThroneOfGames.API.Swagger;

/// <summary>Marca o cadeado e documenta 401 e 403 somente nas rotas que exigem autenticação.</summary>
public sealed class FiltroDeSeguranca : IOperationFilter
{
    public const string Esquema = "Bearer";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadados = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var autorizacoes = metadados.OfType<IAuthorizeData>().ToList();
        if (autorizacoes.Count == 0 || metadados.OfType<IAllowAnonymous>().Any())
            return;

        Documentar(operation, context, "401", "Token ausente, inválido ou expirado.");
        if (autorizacoes.Any(a => !string.IsNullOrEmpty(a.Roles)))
            Documentar(operation, context, "403", "O perfil de quem pede não permite esta operação.");

        var referencia = new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = Esquema }
        };
        operation.Security = [new OpenApiSecurityRequirement { [referencia] = new List<string>() }];
    }

    // Uma resposta já declarada na ação é mais específica e é mantida.
    private static void Documentar(OpenApiOperation operation, OperationFilterContext context, string status,
        string descricao) =>
        operation.Responses.TryAdd(status, new OpenApiResponse
        {
            Description = descricao,
            Content =
            {
                ["application/problem+json"] = new OpenApiMediaType
                {
                    Schema = context.SchemaGenerator.GenerateSchema(typeof(ProblemDetails), context.SchemaRepository)
                }
            }
        });
}
