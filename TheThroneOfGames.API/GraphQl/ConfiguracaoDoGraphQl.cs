using ChilliCream.Nitro.App;
using HotChocolate.AspNetCore;
using TheThroneOfGames.API.Models.DTO;

namespace TheThroneOfGames.API.GraphQl;

public static class ConfiguracaoDoGraphQl
{
    public const string Rota = "/graphql";
    public const string RotaDaTela = "/graphql-ui";

    /// <summary>
    /// A tela de consultas, e a leitura do esquema de que ela precisa, ficam ligadas em
    /// desenvolvimento ou com <c>GraphQL:Ide=true</c>.
    /// </summary>
    private static bool ComTela(IHostEnvironment ambiente, IConfiguration configuracao) =>
        ambiente.IsDevelopment() || configuracao.GetValue<bool>("GraphQL:Ide");

    public static IServiceCollection AddFcgGraphQl(this IServiceCollection services, IHostEnvironment ambiente,
        IConfiguration configuracao)
    {
        services.AddHttpContextAccessor();
        services.AddGraphQLServer()
            .AddQueryType<ConsultasDoCatalogo>()
            .AddObjectType<CatalogGameResponse>(tipo => tipo.Name("Game"))
            .DisableIntrospection(!ComTela(ambiente, configuracao))
            .AddErrorFilter(provider =>
            {
                var aplicacao = provider.GetRootServiceProvider();
                return new FiltroDeErrosDoGraphQl(aplicacao.GetRequiredService<IHttpContextAccessor>(),
                    aplicacao.GetRequiredService<ILogger<FiltroDeErrosDoGraphQl>>());
            })
            .ModifyRequestOptions(options => options.ExecutionTimeout = TimeSpan.FromSeconds(10));

        return services;
    }

    public static WebApplication MapFcgGraphQl(this WebApplication app)
    {
        // Exige o mesmo JWT das rotas REST. Só aceita POST, para a consulta não ir parar na URL.
        app.MapGraphQL(Rota)
            .WithOptions((GraphQLServerOptions options) => options.EnableGetRequests = false)
            .WithOptions((NitroAppOptions tela) => tela.Enable = false)
            .RequireAuthorization();

        // A tela é uma página estática, sem dados. O token é informado nela.
        if (ComTela(app.Environment, app.Configuration))
        {
            app.MapNitroApp(RotaDaTela).WithOptions((NitroAppOptions tela) =>
            {
                // Arquivos servidos pela própria API, sem CDN e sem envio de dados de uso.
                tela.ServeMode = ServeMode.Embedded;
                tela.DisableTelemetry = true;
                // Ao salvar as configurações, a tela transforma um endereço relativo em "https://graphql".
                // Com GraphQL:EnderecoDaTela, ela já recebe o endereço completo.
                tela.GraphQLEndpoint = app.Configuration["GraphQL:EnderecoDaTela"] ?? Rota;
                tela.UseBrowserUrlAsGraphQLEndpoint = false;
                tela.Title = "FIAP Cloud Games - GraphQL";
            });
        }

        return app;
    }
}
