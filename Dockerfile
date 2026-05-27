FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /repo

COPY src/MetricsHub.Core/MetricsHub.Core.csproj src/MetricsHub.Core/
COPY src/MetricsHub.Infrastructure/MetricsHub.Infrastructure.csproj src/MetricsHub.Infrastructure/
COPY src/MetricsHub.Api/MetricsHub.Api.csproj src/MetricsHub.Api/
RUN dotnet restore src/MetricsHub.Api/MetricsHub.Api.csproj

COPY src/ src/
RUN dotnet publish src/MetricsHub.Api/MetricsHub.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "MetricsHub.Api.dll"]
