# ─── Build stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files first (layer cache for NuGet restore)
COPY Ledger.slnx .
COPY src/Ledger.API/Ledger.API.csproj                     src/Ledger.API/
COPY src/Ledger.Application/Ledger.Application.csproj     src/Ledger.Application/
COPY src/Ledger.Domain/Ledger.Domain.csproj               src/Ledger.Domain/
COPY src/Ledger.Infrastructure/Ledger.Infrastructure.csproj src/Ledger.Infrastructure/

RUN dotnet restore src/Ledger.API/Ledger.API.csproj

# Copy source and build
COPY src/ src/
RUN dotnet publish src/Ledger.API/Ledger.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# ─── Runtime stage ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Non-root user for security (production best practice)
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "Ledger.API.dll"]
