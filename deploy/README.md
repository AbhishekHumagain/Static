# Deploying Static.API

The GitHub Actions workflow (`.github/workflows/deploy.yml`) builds the image, pushes
it to GHCR and then runs `/docker/static/deploy-api.sh <image>` on the VPS over SSH.
That script owns the container's environment, so the settings below have to be set
there (or in the env file it passes to `docker run` / `docker compose`).

## Required environment

| Variable | Production value | Why |
| --- | --- | --- |
| `Keycloak__BaseUrl` | `http://keycloak:8080` | How the API reaches Keycloak. Must be on the same Docker network as the API. |
| `Keycloak__RequireHttpsMetadata` | `false` | See below. Only safe because this traffic stays on the private network. |
| `Keycloak__PublicBaseUrl` | `https://<your domain>` *(only if browsers reach Keycloak directly)* | Accepts tokens issued under the public hostname as well. |
| `Keycloak__Realm` | `static` | |
| `Keycloak__ClientId` | `static-client` | |
| `Keycloak__ClientSecret` | *(realm client secret)* | |
| `PlantUml__BaseUrl` | `http://plantuml-server:8080` | |
| `ConnectionStrings__DefaultConnection` | *(Postgres)* | |
| `ASPNETCORE_URLS` | `http://+:8080` | Set by the Dockerfile. The host port mapping must target **8080**, not 5200. |

## Why `Keycloak__RequireHttpsMetadata=false` is needed

The container has no `ASPNETCORE_ENVIRONMENT`, so ASP.NET Core defaults to
`Production`, and `RequireHttpsMetadata` then defaults to `true`. With a plain-HTTP
authority (`http://keycloak:8080`) the JWT handler refuses to download Keycloak's
signing keys, so it cannot validate any token.

The symptom is specific and easy to misread: **`/api/auth/login` and
`/api/auth/refresh` keep working while every other endpoint returns 401.** Those two
are anonymous and talk to Keycloak server-to-server, so they never touch the broken
key material.

Setting `Keycloak__RequireHttpsMetadata=false` is appropriate only while Keycloak is
reached over the private Docker network. If the API is ever pointed at a Keycloak on
another host, give it an `https://` URL and drop this variable.

## Diagnosing a 401

The API logs the reason together with the configuration it was using:

```bash
docker logs --tail 200 static-api 2>&1 | grep -i "authentication failed"
```

- `IDX20803: Unable to obtain configuration from …` → `RequireHttpsMetadata` is still on.
- `IDX10205: Issuer validation failed` → the token's `iss` is not in `accepted issuers`;
  set `Keycloak__PublicBaseUrl` to the host in the message, or fix `Keycloak__BaseUrl`.
- `IDX10223: Lifetime validation failed` → clock drift on the VPS; the handler allows none.
