FROM mcr.microsoft.com/dotnet/sdk:8.0 AS builder

ARG GITLAB_USER
ARG GITLAB_ACCESS_TOKEN
ARG SERVICE_NAME

WORKDIR /app

# Copy everything and build
COPY . .

RUN mkdir /https \
    && dotnet dev-certs https -ep /https/aspnetapp.pfx \
    && dotnet dev-certs https --trust \
    && dotnet restore ${SERVICE_NAME}/ \
    && dotnet publish -c Release -o release


# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0

RUN apt-get update && apt-get install -y --no-install-recommends wget && \
    GRPC_HEALTH_PROBE_VERSION=v0.4.13 && \
    wget -qO /bin/grpc_health_probe https://github.com/grpc-ecosystem/grpc-health-probe/releases/download/${GRPC_HEALTH_PROBE_VERSION}/grpc_health_probe-linux-amd64 && \
    chmod +x /bin/grpc_health_probe

# ARG PORT
ARG SERVICE_NAME

# RUN addgroup --system --gid 1000 customgroup \
#     && adduser --system --uid 1000 --ingroup customgroup --shell /bin/sh customuser \
#     && mkdir /https
RUN mkdir /https

WORKDIR /app
    
COPY --from=builder /etc/ssl/certs/ca-certificates.crt /etc/ssl/certs/

COPY --from=builder /https/aspnetapp.pfx /https/
    
COPY --from=builder /app/release .

ENV \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ASPNETCORE_Kestrel__Certificates__Default__Path=/https/aspnetapp.pfx \
    APP=${SERVICE_NAME}
    # ASPNETCORE_URLS=http://0.0.0.0:${PORT} \

# EXPOSE $PORT

# USER customuser

CMD dotnet $APP.dll
