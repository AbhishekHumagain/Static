# Force amd64 — Grpc.Tools protoc binary is linux/amd64 only
FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:10.0 AS builder

WORKDIR /app

# ── Copy solution manifests for layer-cached restore ──────────────────────
COPY Static.sln .
COPY Directory.Packages.props .
COPY nuget.config .

# Copy every .csproj that Static.API depends on (direct + transitive)
COPY Static.API/Static.API.csproj                             Static.API/
COPY Static.Application/Static.Application.csproj             Static.Application/
COPY Static.Domain/Static.Domain.csproj                       Static.Domain/
COPY Static.Infrastructure/Static.Infrastructure.csproj       Static.Infrastructure/
COPY Static.Helper/Static.Helper.csproj                       Static.Helper/
COPY Static.Results/Static.Results.csproj                     Static.Results/
COPY Static.QueryUtils/Static.QueryUtils.csproj               Static.QueryUtils/
COPY Static.OpenTelemetry/Static.OpenTelemetry.csproj         Static.OpenTelemetry/
COPY Static.Cryptography/Static.Cryptography.csproj           Static.Cryptography/
COPY Static.DateTimeProvider/Static.DateTimeProvider.csproj   Static.DateTimeProvider/
COPY Static.MediatR/Static.MediatR.csproj                     Static.MediatR/
COPY Static.Redis/Static.Redis.csproj                         Static.Redis/
COPY Static.UserSession/Static.UserSession.csproj             Static.UserSession/
COPY Static.EntityFrameworkCore/Static.EntityFrameworkCore.csproj Static.EntityFrameworkCore/
COPY Static.Protos/Static.Protos.csproj                       Static.Protos/

RUN dotnet restore Static.API/Static.API.csproj \
    --packages /root/.nuget/packages

# ── Copy all source and publish ───────────────────────────────────────────
COPY Static.API/               Static.API/
COPY Static.Application/       Static.Application/
COPY Static.Domain/            Static.Domain/
COPY Static.Infrastructure/    Static.Infrastructure/
COPY Static.Helper/            Static.Helper/
COPY Static.Results/           Static.Results/
COPY Static.QueryUtils/        Static.QueryUtils/
COPY Static.OpenTelemetry/     Static.OpenTelemetry/
COPY Static.Cryptography/      Static.Cryptography/
COPY Static.DateTimeProvider/  Static.DateTimeProvider/
COPY Static.MediatR/           Static.MediatR/
COPY Static.Redis/             Static.Redis/
COPY Static.UserSession/       Static.UserSession/
COPY Static.EntityFrameworkCore/ Static.EntityFrameworkCore/
COPY Static.Protos/            Static.Protos/

RUN dotnet publish Static.API/Static.API.csproj \
    -c Release \
    -o /app/release

# ── Runtime ───────────────────────────────────────────────────────────────
FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

COPY --from=builder /app/release .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Static.API.dll"]
