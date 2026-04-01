FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:10.0 AS builder

WORKDIR /app

# Copy everything needed for restore first (for layer caching)
COPY Static.sln .
COPY Directory.Packages.props .
COPY nuget.config .
COPY Static.Keycloak/Static.Keycloak.csproj Static.Keycloak/

# Restore — separate layer so it's cached unless csproj changes
RUN dotnet restore Static.Keycloak/Static.Keycloak.csproj \
    --packages /root/.nuget/packages

# Copy source and publish in one step to avoid package-not-found issues
# with Central Package Management after a cached restore
COPY Static.Keycloak/ Static.Keycloak/

RUN dotnet publish Static.Keycloak/Static.Keycloak.csproj \
    -c Release \
    -o /app/release

# ── Runtime ─────────────────────────────────────────────────────────────────
FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

COPY --from=builder /app/release .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Static.Keycloak.dll"]
