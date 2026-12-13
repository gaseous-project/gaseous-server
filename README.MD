[![.NET](https://github.com/gaseous-project/gaseous-server/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gaseous-project/gaseous-server/actions/workflows/dotnet.yml) [![Nightly](https://github.com/gaseous-project/gaseous-server/actions/workflows/BuildNightly.yml/badge.svg)](https://github.com/gaseous-project/gaseous-server/actions/workflows/BuildNightly.yml) [![Build Release Docker Image](https://github.com/gaseous-project/gaseous-server/actions/workflows/BuildDockerOnTag-Release.yml/badge.svg)](https://github.com/gaseous-project/gaseous-server/actions/workflows/BuildDockerOnTag-Release.yml)
# <img src="./logo.png" height="28" style="float: right;" /> Gaseous Server

This is the server for the Gaseous system. It offers ROM and title management, as well as some basic in browser emulation of those ROMs.

> Version 1.7.0 and later contain user authentication, and can be exposed to the internet. However, it is recommended to not expose the server to the internet if you're not actively using it remotely, or if you have alternative means to access it remotely like a VPN.

> While we do our best to stay on top of server security, if you expose the server to the internet **you do so at your own risk**.

## Screenshots
![Library](./gaseous-server/wwwroot/screenshots/Library.png)
![Game](./gaseous-server/wwwroot/screenshots/Game.png)
![Emulator](./gaseous-server/wwwroot/screenshots/Emulator.png)

## Requirements
* MariaDB 11.1.2+ (preferred) or MySQL Server 8+
  * These are the database versions Gaseous has been tested and developed against. Your mileage may vary with earlier versions.
  * MariaDB is the preferred database server, while MySQL will continue to be supported for existing users (they should be interchangable).
  * Note that due to the earlier database schema using MySQL specific features, moving to MariaDB from MySQL will require rebuilding your database from scratch. The "Library Scan" background task can be used to re-import all titles.
* ffmpeg
* Internet Game Database API Key. See: https://api-docs.igdb.com/#account-creation - only required when not using the Hasheous proxy

# Installation
See https://github.com/gaseous-project/gaseous-server/wiki/Installation for installation instructions.

Docker images default to `/home/gaseous/.gaseous-server` for configuration and data. Set `GASEOUS_CONFIG_PATH` to override it, and ensure the chosen directory is mounted and writable by the `gaseous` user.

## Deployment security

- Do not expose Gaseous to the internet until the first-run wizard has been completed. On a fresh installation, the first person to complete the wizard creates the administrator account.
- Use HTTPS for untrusted networks, normally through a reverse proxy such as Caddy or Nginx. The supplied Compose configuration publishes the web port on all host interfaces; restrict the host binding or firewall as appropriate.
- Configure the IP addresses or CIDR networks of trusted reverse proxies in `ReverseProxyConfiguration.KnownProxies` and `KnownNetworks` in `config.json` (or `knownproxies` and `knownnetworks` as comma-separated Docker environment variables). Loopback proxies are trusted by default. Only trust proxies that overwrite client-supplied forwarded headers.
- Password logins are limited to 20 attempts per IP per five minutes. Five incorrect passwords temporarily lock the account for 15 minutes. Limits are maintained per server instance; use a shared proxy limiter if running multiple instances.
- External sign-in automatically links accounts by email and relies on the identity provider for authentication and any 2FA. Use only providers that verify email addresses. OIDC role and group claims can grant Gaseous roles, including Admin; ensure users cannot modify those claims.
- Protect the configuration directory and its backups: they can contain database and identity-provider secrets. Data Protection keys are stored in `data-protection-keys` in that directory; back them up securely and keep them private. Moving to this key location can sign users out and invalidate outstanding tokens. Instances sharing cookies must use the same protected key directory.
- Unknown webroot file types remain served, and a restrictive Content Security Policy is not enabled. Avoid placing private files in the webroot and apply compatible browser security headers at the reverse proxy.

### Optional built-in HTTPS

The public HTTP listener remains enabled by default. To additionally enable HTTPS, configure the ASP.NET Core `Https` settings in `appsettings.Production.json` or with environment variables:

```text
Https__Enabled=true
Https__Port=5199
Https__CertificatePath=/certs/server.pem
Https__PrivateKeyPath=/certs/server.key
Https__ChainPath=/certs/chain.pem
Https__RedirectHttp=false
```

`ChainPath` is optional; a PEM certificate file may also contain its intermediate chain. For a PFX/P12 file, set `CertificatePath` to that file and omit `PrivateKeyPath`; set `Https__CertificatePassword` if the private key is encrypted. PEM private keys can also use that password setting. Mount certificate files read-only and restrict access to private keys and passwords. Restart the server after changing them.

Set `Https__RedirectHttp=true` to redirect public HTTP to HTTPS. Ensure the configured HTTPS port is reachable at the same port through any container port mapping. The separate loopback-only process-host port remains HTTP and is not redirected. Clients must independently trust the certificate issuer, including any private CA or self-signed certificate. Client-certificate authentication is not supported.

# Adding Content
1. (Optional) Import signatures: see https://github.com/gaseous-project/gaseous-server/wiki/Signatures
2. Add ROMs: see https://github.com/gaseous-project/gaseous-server/wiki/Adding-ROMs

# Friends of Gaseous
* [EmulatorJS](https://github.com/EmulatorJS/EmulatorJS): A fantastic (and fast) Javascript based implementation of RetroArch, supporting a wide variety of platforms. Discord: https://discord.gg/6akryGkETU
* [RomM](https://github.com/zurdi15/romm): Another self hosted ROM manager. Discord: https://discord.gg/P5HtHnhUDH

# Discord Server
Join our Discord server: https://discord.gg/Nhu7wpT3k4

## Tests

Run unit tests locally:

```
dotnet test gaseous-server.Tests/gaseous-server.Tests.csproj
```

The test suite covers:
- JSON and binary response handling in `HTTPComms.SendRequestAsync`
- `Retry-After` parsing and retry behavior
- Cancellation token behavior