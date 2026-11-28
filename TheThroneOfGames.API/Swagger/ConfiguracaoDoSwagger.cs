using Microsoft.OpenApi.Models;

namespace TheThroneOfGames.API.Swagger;

public static class ConfiguracaoDoSwagger
{
    private const string Descricao = """
        Cadastro de usuários, catálogo, promoções e biblioteca de jogos da FIAP Cloud Games.

        **Primeiro acesso**

        1. `POST /api/usuario/pre-register` cria a conta.
        2. `POST /api/usuario/activate` ativa a conta com o token devolvido pelo cadastro. O token só
           aparece na resposta no ambiente de demonstração.
        3. `POST /api/usuario/login` devolve o JWT.
        4. Clique em **Authorize** e cole o JWT.

        A conta de administrador vem da configuração inicial da API ou de outro administrador.

        Os erros seguem o formato `application/problem+json`, com `correlationId` e `traceId`.
        As recusas por regra de negócio trazem também um `code`.
        """;

    public static IServiceCollection AddFcgSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        return services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FIAP Cloud Games API",
                Version = "v1",
                Description = Descricao
            });

            options.IncludeXmlComments(
                Path.Combine(AppContext.BaseDirectory, $"{typeof(ConfiguracaoDoSwagger).Assembly.GetName().Name}.xml"));

            options.AddSecurityDefinition(FiltroDeSeguranca.Esquema, new OpenApiSecurityScheme
            {
                Description = "Cole só o token devolvido pelo login. O prefixo Bearer é acrescentado sozinho.",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            // A ordem importa: o de respostas também ajusta o 401 e o 403 que o de segurança cria.
            options.OperationFilter<FiltroDeSeguranca>();
            options.OperationFilter<FiltroDeRespostas>();
            options.SchemaFilter<FiltroDeExemplos>();
            options.SchemaFilter<FiltroDoProblema>();
            options.DocumentFilter<FiltroDeSecoes>();
        });
    }

    /// <summary>
    /// O Swagger fica ligado em desenvolvimento. Nos demais ambientes, só com
    /// <c>Swagger:Enabled=true</c>.
    /// </summary>
    public static WebApplication UseFcgSwagger(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !app.Configuration.GetValue<bool>("Swagger:Enabled"))
            return app;

        app.UseSwagger();
        app.UseSwaggerUI(ui =>
        {
            ui.SwaggerEndpoint("/swagger/v1/swagger.json", "FIAP Cloud Games API v1");
            ui.DocumentTitle = "FIAP Cloud Games - Swagger";
            ui.DisplayRequestDuration();
            ui.DefaultModelsExpandDepth(0);
        });
        return app;
    }
}
