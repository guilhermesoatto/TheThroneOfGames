# Multi-stage Dockerfile for TheThroneOfGames.API
# As imagens base são fixadas por digest (regra M-08). Para atualizar, troque o digest pelo do
# índice atual da tag.

# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d AS build
WORKDIR /src

# Copy project files
COPY ["TheThroneOfGames.API/TheThroneOfGames.API.csproj", "TheThroneOfGames.API/"]
COPY ["TheThroneOfGames.Application/TheThroneOfGames.Application.csproj", "TheThroneOfGames.Application/"]
COPY ["TheThroneOfGames.Domain/TheThroneOfGames.Domain.csproj", "TheThroneOfGames.Domain/"]
COPY ["TheThroneOfGames.Infrastructure/TheThroneOfGames.Infrastructure.csproj", "TheThroneOfGames.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "TheThroneOfGames.API/TheThroneOfGames.API.csproj"

# Copy source code
COPY TheThroneOfGames.API/ TheThroneOfGames.API/
COPY TheThroneOfGames.Application/ TheThroneOfGames.Application/
COPY TheThroneOfGames.Domain/ TheThroneOfGames.Domain/
COPY TheThroneOfGames.Infrastructure/ TheThroneOfGames.Infrastructure/

# Build
WORKDIR "/src/TheThroneOfGames.API"
RUN dotnet build "TheThroneOfGames.API.csproj" -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "TheThroneOfGames.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:aac50ceef10391e78a899e3d2ccd00bbafa2dcb56ccf4586cbccf00edb84fc21 AS runtime
WORKDIR /app

# curl é exigido pelo HEALTHCHECK abaixo — a imagem base não o inclui por padrão, então sem
# isso o healthcheck falha sempre (reporta "unhealthy" mesmo com a API respondendo normalmente).
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Copy published application
COPY --from=publish /app/publish .

# Usuário não-root: a imagem base .NET 10 já provê o usuário/grupo "app" (UID 1654).
RUN chown -R app:app /app

# Health check (curl -f já retorna != 0 em falha HTTP)
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD ["curl", "-f", "http://localhost:80/api/usuario/public-info"]

# Expose port
EXPOSE 80

# Switch to non-root user
USER app

# Run application
ENTRYPOINT ["dotnet", "TheThroneOfGames.API.dll"]
