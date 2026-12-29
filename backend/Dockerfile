# Multi-stage non-root container build for Infrastructure Explorer API (.NET 10 LTS)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/InfrastructureExplorer.slnx backend/
COPY backend/src/InfrastructureExplorer.Domain/InfrastructureExplorer.Domain.csproj backend/src/InfrastructureExplorer.Domain/
COPY backend/src/InfrastructureExplorer.Infrastructure/InfrastructureExplorer.Infrastructure.csproj backend/src/InfrastructureExplorer.Infrastructure/
COPY backend/src/InfrastructureExplorer.Api/InfrastructureExplorer.Api.csproj backend/src/InfrastructureExplorer.Api/

RUN dotnet restore backend/src/InfrastructureExplorer.Api/InfrastructureExplorer.Api.csproj

COPY backend/src/ backend/src/
RUN dotnet publish backend/src/InfrastructureExplorer.Api/InfrastructureExplorer.Api.csproj \
    --configuration Release \
    --no-restore \
    -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Auth__EnableSyntheticDevAuth=false

COPY --from=build /app/publish ./
USER app
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=15s --retries=3 \
    CMD ["sh", "-c", "wget -qO- http://127.0.0.1:8080/health/ready || exit 1"]

ENTRYPOINT ["dotnet", "InfrastructureExplorer.Api.dll"]
