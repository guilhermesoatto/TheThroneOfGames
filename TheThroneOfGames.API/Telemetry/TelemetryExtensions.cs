using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace TheThroneOfGames.API.Telemetry
{
    /// <summary>
    /// Configuração de observabilidade da API.
    /// </summary>
    public static class TelemetryExtensions
    {
        public const string ServiceName = "TheThroneOfGames.API";

        /// <summary>
        /// Add OpenTelemetry distributed tracing (APM). Métricas continuam via prometheus-net
        /// (UseHttpMetrics/MapMetrics em Program.cs) — este método cobre só tracing.
        /// Exporta para o console (stdout do container) para inspeção via `docker compose logs api`
        /// sem depender de um collector/backend externo (Jaeger/Datadog/NewRelic) na entrega acadêmica.
        /// </summary>
        public static IServiceCollection AddApplicationTracing(this IServiceCollection services)
        {
            services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(ServiceName))
                .WithTracing(tracing => tracing
                    .AddAspNetCoreInstrumentation(options =>
                        // Sem isso, o scrape do Prometheus em /metrics (a cada 5s, ver
                        // monitoring/prometheus.yml) gera um span a cada request e afoga o
                        // console com ruído de infraestrutura em vez de tráfego de negócio.
                        options.Filter = httpContext => !httpContext.Request.Path.StartsWithSegments("/metrics"))
                    .AddHttpClientInstrumentation()
                    .AddSource(ServiceName)
                    .AddConsoleExporter());

            return services;
        }
    }
}
