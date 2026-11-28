using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Prometheus;
using Serilog;
using Serilog.Events;
using Serilog.Filters;
using Serilog.Formatting.Compact;
using TheThroneOfGames.API.Composition;
using TheThroneOfGames.API.Http;
using TheThroneOfGames.API.Middleware;
using TheThroneOfGames.API.Telemetry;
using TheThroneOfGames.Application.Identidade;
using TheThroneOfGames.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Logs estruturados (JSON) via Serilog — substitui o logger de console padrão do ASP.NET Core.
// CorrelationId é anexado por request via CorrelationIdMiddleware (LogContext.PushProperty).
builder.Host.UseSerilog((context, configuration) =>
    configuration
        .ReadFrom.Configuration(context.Configuration)
        // As mensagens internas do ASP.NET trazem a URL com a query string, que no /activate leva
        // o token de ativação. O resumo de cada requisição vem do UseSerilogRequestLogging, sem ela.
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Service", TelemetryExtensions.ServiceName)
        // Scrape do Prometheus em /metrics acontece a cada 5s (monitoring/prometheus.yml) e
        // não é tráfego de negócio — excluído pra não afogar o log com ruído de infraestrutura.
        .Filter.ByExcluding(Matching.WithProperty<string>("RequestPath", p => p == "/metrics"))
        .WriteTo.Console(new RenderedCompactJsonFormatter()));

// Get connection string
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("DefaultConnection is not configured.");

// Banco, repositórios, casos de uso e adaptadores (raiz de composição)
builder.Services.AddFcgServices(connectionString);

// APM leve: tracing distribuído via OpenTelemetry (exportado para o console/stdout).
// Métricas seguem via prometheus-net (UseHttpMetrics/MapMetrics abaixo).
builder.Services.AddApplicationTracing();

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
// A chave não é versionada: vem de user-secrets (desenvolvimento) ou da variável Jwt__Key.
// Falha no startup, e não só no primeiro request autenticado.
var jwtKey = jwtSettings["Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key ausente ou com menos de 32 bytes. Use 'dotnet user-secrets set \"Jwt:Key\" \"<chave>\" --project TheThroneOfGames.API' ou a variável de ambiente Jwt__Key.");
}
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddAuthorization();
builder.Services.AddControllers(); // Adiciona suporte a controllers
// Todo erro, inclusive 401, 403, 404 e corpo inválido, sai como problem+json com os IDs da requisição.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    ProblemaPadrao.Completar(context.ProblemDetails, context.HttpContext));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Opcional: Personalizar a documenta��o do Swagger
    // Voc� pode adicionar informa��es sobre sua API aqui.
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Minha Super Minimal API", // T�tulo da sua API
        Version = "v1", // Vers�o da API
        Description = "Uma API de exemplo para gerenciar produtos e clientes.", // Descri��o
        TermsOfService = new Uri("https://example.com/terms"), // Termos de Servi�o (opcional)
        Contact = new Microsoft.OpenApi.Models.OpenApiContact // Contato (opcional)
        {
            Name = "Seu Nome",
            Email = "seu.email@example.com"
        },
        License = new Microsoft.OpenApi.Models.OpenApiLicense // Licen�a (opcional)
        {
            Name = "Licen�a MIT",
            Url = new Uri("https://opensource.org/licenses/MIT")
        }

    });
    // Add JWT Bearer authentication to Swagger (Authorize button)
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "Insira o token JWT no campo: 'Bearer {token}'\n\nExemplo: 'Bearer eyJhbGci...'.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] { }
        }
    });
});

var app = builder.Build();

// Aplica as migrations pendentes automaticamente no startup (necessário para
// `docker-compose up` funcionar em um ambiente limpo, sem passo manual de `dotnet ef database update`).
// Só faz sentido em provider relacional — nos testes (WebApplicationFactory + EF InMemory)
// o provider não é relacional e `Migrate()` lançaria exceção.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<MainDbContext>();
    if (dbContext.Database.IsRelational())
    {
        dbContext.Database.Migrate();
    }

    // Primeiro administrador (regra R1): vem de Seed:Admin:* (user-secrets ou variáveis de ambiente).
    var adminSettings = app.Configuration.GetSection("Seed:Admin");
    var seedResult = await scope.ServiceProvider.GetRequiredService<AdminSeeder>()
        .SeedAsync(adminSettings["Name"], adminSettings["Email"], adminSettings["Password"]);
    var seedLogLevel = seedResult == AdminSeedResult.EmailBelongsToRegularUser ? LogLevel.Warning : LogLevel.Information;
    app.Logger.Log(seedLogLevel, "Seed do administrador: {SeedResult}", seedResult);
}

// Configure o pipeline HTTP para usar Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "TheThroneOfGames API v1"));
}

app.UseHttpsRedirection();

// Correlation ID por request — propagado nos logs estruturados e no header de resposta.
app.UseMiddleware<CorrelationIdMiddleware>();

// Global exception handling middleware
app.UseMiddleware<ExceptionMiddleware>();

app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext = UsuarioNoLogMiddleware.EnriquecerResumo);

// Preenche o corpo das respostas de erro que sairiam vazias (autenticação e rotas inexistentes).
app.UseStatusCodePages();

// Métricas Prometheus (scrape em /metrics, ver monitoring/prometheus.yml)
app.UseHttpMetrics();

app.UseAuthentication();
app.UseMiddleware<UsuarioNoLogMiddleware>();
app.UseAuthorization();

app.MapControllers(); // Garante que os controllers sejam mapeados
app.MapMetrics(); // Expõe /metrics para o Prometheus

app.Run(); // Mantém a aplicação rodando

public partial class Program { }
