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
| `Keycloak__PublicBaseUrl` | `https://<your domain>` | Required whenever Keycloak has `KC_HOSTNAME` set: it stamps that hostname into `iss`, which the API would otherwise reject. |
| `Keycloak__Realm` | `static` | |
| `Keycloak__ClientId` | `static-client` | |
| `Keycloak__ClientSecret` | *(realm client secret)* | |
| `PlantUml__BaseUrl` | `http://plantuml-server:8080` | |
| `ConnectionStrings__DefaultConnection` | *(Postgres)* | |
| `ASPNETCORE_URLS` | `http://+:8080` | Set by the Dockerfile. The host port mapping must target **8080**, not 5200. |
| `App__EndUserAppUrl` | `https://<your domain>` | Front-end base URL. Teacher-invitation links are built from it. |
| `Email__Host` *(and `Port`, `UseSsl`, `Username`, `Password`, `FromAddress`)* | *(your SMTP relay)* | Optional. Without it invitations are still issued and valid, but no email is sent — see below. |
| `Invitations__ExpiryHours` | `72` *(default)* | How long an invitation link stays redeemable. |

## Keycloak's hostname settings no longer affect token validation

Historically this deployment also needed `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true` on the
keycloak service. It does not any more, and you should not need to set it.

The problem it worked around: `KC_HOSTNAME` makes Keycloak advertise the **public** URL
everywhere, including the `jwks_uri` inside the discovery document it serves on the
private network. The API container cannot resolve that public hostname, so it fetched the
metadata, failed to fetch the key set behind it, and ended up with **no signing keys at
all** — every token rejected with *"The signature key was not found"*, regardless of its
`kid`, while `/auth/login` kept working because it never validates a token.

The API now takes signing keys from `Keycloak__BaseUrl` directly rather than from the
advertised `jwks_uri` (see `KeycloakConfigurationRetriever`). Keys come from the same
realm either way; the only change is that their address comes from configuration instead
of a field in a document, which also removes a dependency on public DNS, TLS and hairpin
routing. Verified against a Keycloak configured with an unresolvable `KC_HOSTNAME` and no
backchannel-dynamic flag: tokens validate.

The startup log states where keys are being read from:

```bash
docker logs static-api 2>&1 | grep -i "Keycloak authentication active"
```

If you ever point the API at a Keycloak on another host, that address is what must be
reachable — the discovery document's own `jwks_uri` is ignored.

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

A quick way to tell these apart from outside, without SSH: send a syntactically valid
JWT with a junk signature and read the `WWW-Authenticate` header.

```bash
curl -s -i -H "Authorization: Bearer <header>.<payload>.<junk>" \
  https://<your domain>/api/playground/lessons?category=OOP | head -8
```

| `error_description` | Meaning |
| --- | --- |
| *(200 response wrapping `{"code":500}`)* | `RequireHttpsMetadata` is still on |
| `The issuer '…' is invalid` | the token's `iss` is not accepted — check `Keycloak__PublicBaseUrl` |
| `The signature key was not found` | the key set is empty or wrong — check that `Keycloak__BaseUrl` is reachable from the container and serves the realm that issued the token |
| `The signature is invalid` | configuration is correct; that particular signature failed |
| `The token expired at '…'` | configuration is correct; the token is simply old |

Vary the `iss` in the payload to find which issuer the API accepts: whichever value
stops producing *"The issuer … is invalid"* is its configured one.

## Teacher invitations without a mail server

Teachers cannot self-register. An administrator issues an invitation and the invitee
redeems a single-use link, so the link has to reach them somehow.

If `Email__Host` is unset the application does not fail — it logs the message and returns
the acceptance link to the administrator who created it, which the admin UI shows with a
copy button. That makes the feature usable before SMTP exists, and the same code path
starts sending email the moment the host is configured; no redeployment of anything else
is needed.

Two things to set even when you have no SMTP relay:

- `App__EndUserAppUrl` — invitation links are built from it. Wrong value, unusable links.
- `Invitations__AcceptPath` — only if the front-end route ever moves from `/invite`.

To check which sender is active, look for this line at startup:

```bash
docker logs static-api 2>&1 | grep -i "Email is not configured"
```

It appears per unsent message, with the full invitation link in the body.

## Profile photos are stored in Postgres, not object storage

This deployment has no S3 bucket — `AWS__AccessKey`/`AWS__SecretKey` are placeholders —
so avatars go in the database, in a `UserAvatar` table keyed by the user's id.

That is a deliberate trade. A file written inside the container would not survive a
redeploy, and the alternative of standing up object storage is a lot of moving parts for
an image that is a few tens of kilobytes. Avatars are capped at 512 KB server-side, and
the browser downscales to 256px before uploading, so rows stay small. They sit in their
own table rather than on `User` so that reading a profile does not load the image bytes.

Nothing extra to configure. Two things worth knowing:

- `GET /api/profile/photo/{userId}` is **anonymous**, because an `<img>` tag cannot send a
  bearer token. The id is the unguessable Keycloak subject and the response is only the
  picture, so it exposes nothing an authenticated page would not already show. If that is
  ever not acceptable, the alternative is signed URLs.
- Only PNG, JPEG and WebP are accepted, and the file's magic bytes are checked against the
  declared content type. SVG is refused outright: it is a document that can carry script,
  and an avatar has no need for it.

If you later add object storage, the change is confined to the upload and serve handlers;
`User.PhotoUrl` already holds whatever path or URL the image lives at.
