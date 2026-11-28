using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TheThroneOfGames.API.Services;
using TheThroneOfGames.API.Telemetry;
using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Application.Bibliotecas;
using TheThroneOfGames.Application.Catalogo;
using TheThroneOfGames.Application.Identidade;
using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Infrastructure.Events;
using TheThroneOfGames.Infrastructure.Persistence;
using TheThroneOfGames.Infrastructure.Security;

namespace TheThroneOfGames.API.Composition;

/// <summary>Raiz de composição: o único lugar que liga portas a implementações.</summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddFcgServices(this IServiceCollection services, string connectionString,
        string? consultaDaBiblioteca = null, OpcoesDoMongo? mongo = null)
    {
        // Infraestrutura
        // O EF registraria a exceção de toda gravação recusada, e a mensagem do SQL Server repete o valor
        // duplicado, como um e-mail. A exceção continua subindo: o ExceptionMiddleware decide o que vai ao log.
        services.AddDbContext<MainDbContext>(options => options
            .UseSqlServer(connectionString)
            .ConfigureWarnings(warnings => warnings.Ignore(CoreEventId.SaveChangesFailed, RelationalEventId.CommandError)));
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IJogoRepository, JogoRepository>();
        services.AddScoped<IPromocaoRepository, PromocaoRepository>();
        services.AddScoped<IBibliotecaRepository, BibliotecaRepository>();
        services.AddScoped(typeof(IConsultaDaBiblioteca), VersaoDaConsulta(consultaDaBiblioteca));
        services.AddSingleton<ISenhaHasher, SenhaHasherPbkdf2>();
        services.AddScoped<PublicadorDeEventosEmLog>();
        if (mongo is not null)
        {
            services.AddSingleton(mongo);
            services.AddSingleton<FilaDeEventos>();
            services.AddSingleton<ArmazemDeEventosNoMongo>();
            services.AddHostedService<GravadorDeEventosNoMongo>();
        }

        // Métricas -> cópia no Mongo (quando configurada) -> log.
        services.AddScoped<IPublicadorDeEventos>(provider =>
        {
            IPublicadorDeEventos destino = provider.GetRequiredService<PublicadorDeEventosEmLog>();
            if (mongo is not null)
            {
                destino = new PublicadorParaOMongo(destino, provider.GetRequiredService<FilaDeEventos>(),
                    provider.GetRequiredService<IContextoDeCorrelacao>());
            }

            return new PublicadorComMetricas(destino);
        });
        services.AddSingleton(TimeProvider.System);

        // Aplicação
        services.AddScoped<UsuarioService>();
        services.AddScoped<AdminSeeder>();
        services.AddScoped<JogoService>();
        services.AddScoped<PromocaoService>();
        services.AddScoped<CatalogoService>();
        services.AddScoped<BibliotecaService>();

        // API
        services.AddHttpContextAccessor();
        services.AddScoped<IContextoDeCorrelacao, ContextoDeCorrelacaoHttp>();
        services.AddScoped<EmissorDeToken>();

        return services;
    }

    // A chave Biblioteca:Consulta escolhe entre as duas versões, para comparar o desempenho.
    private static Type VersaoDaConsulta(string? valor) => valor?.ToUpperInvariant() switch
    {
        null or "" or "EF" => typeof(ConsultaDaBibliotecaEf),
        "DAPPER" => typeof(ConsultaDaBibliotecaDapper),
        _ => throw new InvalidOperationException($"Biblioteca:Consulta aceita EF ou Dapper, e veio '{valor}'.")
    };
}
