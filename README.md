# Smart Blind System

Smart Blind System is a .NET API for an assistive system intended for blind and visually impaired users. It provides account and medical-profile features and accepts SOS alerts from registered smart bracelets; it stores alerts and queues a notification record for later processing.

## Features

- Register and sign in with email and password, issue JWTs, and support Google sign-in.
- Read and update an account profile and change or reset its password.
- Create and manage medical profiles, allergies, medications, chronic diseases, and medical-history entries.
- Accept authenticated SOS alerts for devices owned by the caller, validate their coordinates, save the alert, and add a pending notification-outbox record.
- Use SQL Server through Entity Framework Core migrations.

Password requests use the same 8–20 character rule: at least one uppercase letter, one digit, and one of `@$!%*?&`.

### Planned / not implemented

- The SOS outbox has no delivery worker. SMS delivery and notification delivery to emergency contacts are not implemented.
- The smart-glasses detection controller has no active action; there is no detection or object-recognition implementation.
- There are no device-management API endpoints or firmware in this repository.
- Rate limiting, account lockout configuration, and HTTPS enforcement are not configured.
- The medical-data controllers other than `MedicalProfileController` do not declare authorization attributes. See the API table before exposing the API.

## Tech stack

| Component | Version / implementation |
|---|---|
| .NET and ASP.NET Core | .NET 8 |
| Persistence | Entity Framework Core 8.0.20 and SQL Server provider 8.0.20 |
| Identity and JWT | ASP.NET Core Identity; JWT Bearer 8.0.21 |
| Google sign-in | Google authentication 8.0.0 and Google.Apis.Auth 1.70.0 |
| Email | MailKit 4.16.0 |
| Object mapping | AutoMapper 15.1.4 |
| API documentation | Swashbuckle.AspNetCore 6.6.2 |
| Tests | xUnit 2.9.2, Microsoft.NET.Test.Sdk 17.12.0, EF Core InMemory 8.0.20 |
| Container images | .NET SDK 8.0 and ASP.NET runtime 8.0 |

## Architecture

- `Smart_Blind_System` is the ASP.NET Core API: controllers, DTOs, authentication setup, Swagger, and email integration.
- `BlindSystem.Domain` contains entities and service/repository contracts.
- `BlindSystem.Infrastructure` implements EF Core persistence, repositories, specifications, the DbContext, and SQL Server migrations.
- `BlindSystem.Service` contains authentication, user, medical-profile, and SOS outbox services.
- `SmartBlindSystem.Tests` contains unit tests for JWT lifetime, password rules, mapping, medical-profile specifications, and SOS handling.

```text
Smart_Blind_System (API)
  ├── BlindSystem.Domain
  ├── BlindSystem.Infrastructure ── BlindSystem.Domain
  └── BlindSystem.Service ───────── BlindSystem.Domain
                                      BlindSystem.Infrastructure

SmartBlindSystem.Tests ── API, Domain, Infrastructure, Service
```

## Getting started

### Prerequisites

- .NET 8 SDK.
- A SQL Server instance reachable from the API.
- The EF Core command-line tool at version 8.0.20 for migrations.

The repository does not include a SQL Server Compose file. The root Dockerfile builds the API image; it does not provision the database.

If you need a local SQL Server and have Docker Desktop, start a development container with a named data volume. Set a strong local password in the environment first:

```powershell
$env:MSSQL_SA_PASSWORD = "<your-local-password>"
docker run --name smartblind-sql `
  -e "ACCEPT_EULA=Y" `
  -e MSSQL_SA_PASSWORD `
  -p 14330:1433 `
  -v smartblind-sql-data:/var/opt/mssql `
  -d mcr.microsoft.com/mssql/server:2022-latest
```

The named volume keeps database files when the container stops. The SQL Server host port is `14330`; if that port is in use, choose another available port and use it in the connection strings below. Stop the container with `docker stop smartblind-sql`; the volume remains available for the next run.

### Clone and configure

Clone from the directory where you keep projects, then run the configuration commands from the new repository root. Replace the angle-bracketed placeholders locally; do not commit credentials.

```powershell
git clone https://github.com/mahmoud-S-hassan/SmartBlindSystem.git
Set-Location SmartBlindSystem

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,14330;Database=SmartBlindSystem;User Id=sa;Password=<your-local-password>;TrustServerCertificate=True" --project .\Smart_Blind_System\Smart_Blind_System.API.csproj
dotnet user-secrets set "JWT:Key" "<at-least-32-random-characters>" --project .\Smart_Blind_System\Smart_Blind_System.API.csproj
dotnet user-secrets set "JWT:Issuer" "SmartBlindSystem.Local" --project .\Smart_Blind_System\Smart_Blind_System.API.csproj
dotnet user-secrets set "JWT:ValidAudience" "SmartBlindSystem.Local" --project .\Smart_Blind_System\Smart_Blind_System.API.csproj
dotnet user-secrets set "JWT:DurationInDays" "30" --project .\Smart_Blind_System\Smart_Blind_System.API.csproj
```

For Google sign-in, also configure `Google:ClientId` and `Google:ClientSecret`. For password-reset email delivery, configure the SMTP settings in the configuration table below. Those integrations are not needed just to start the API.

### Apply migrations and run

Install or update `dotnet-ef` to match the EF Core 8 project dependencies:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.20
```

If `dotnet-ef` is already installed at another version, update it with:

```powershell
dotnet tool update --global dotnet-ef --version 8.0.20
```

Apply migrations from the repository root:

```powershell
dotnet ef database update --project .\BlindSystem.Infrastructure\BlindSystem.Infrastructure.csproj --startup-project .\Smart_Blind_System\Smart_Blind_System.API.csproj
```

Run the API in Development over HTTP:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:PORT = "8080"
dotnet run --project .\Smart_Blind_System\Smart_Blind_System.API.csproj --no-launch-profile
```

Open the Swagger UI at `http://localhost:8080/`; the OpenAPI document is at `http://localhost:8080/swagger/v1/swagger.json`. The UI is configured at `/`, not `/swagger`. `Program.cs` binds HTTP using `PORT` (default `8080`) and has HTTPS redirection commented out, so the HTTPS launch profile should not be treated as an HTTPS endpoint.

## Configuration

Use user-secrets for local development or environment variables for deployment. Environment-variable names use double underscores in place of colons (for example, `JWT__Key`).

| Configuration key | Required for | Description |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | Database-backed API operations | SQL Server connection string. |
| `JWT:Key` | Creating and validating application JWTs | Signing key. The code does not enforce a minimum length; use at least 32 random characters. |
| `JWT:Issuer` | Creating and validating application JWTs | Expected token issuer. |
| `JWT:ValidAudience` | Creating and validating application JWTs | Audience expected by the code (the setting is named `ValidAudience`, not `Audience`). |
| `JWT:DurationInDays` | JWT lifetime | Positive finite number of days; defaults to 30 when unset. |
| `Google:ClientId` | Google sign-in | OAuth client ID and token audience. |
| `Google:ClientSecret` | Google authentication middleware | OAuth client secret. |
| `MailSettings:Server` | Password-reset email | SMTP server hostname. |
| `MailSettings:Port` | Password-reset email | SMTP port; the mail service connects using STARTTLS. |
| `MailSettings:SenderEmail` | Password-reset email | Sender address and SMTP authentication username. |
| `MailSettings:Password` | Password-reset email | SMTP authentication password. |

The Google settings are only needed for Google sign-in. Mail settings are read when the password-reset email is sent, not when the app starts.

## API overview

Routes use the shared `api/[controller]` prefix. “Yes” means the action or controller has `[Authorize]`; “No” means no authorization attribute is declared and the application has no global fallback authorization policy.

| Area | Method | Route | Auth |
|---|---|---|---|
| Account | POST | `/api/Account/CreateNewAccount` | No |
| Account | POST | `/api/Account/signin` | No |
| Account | POST | `/api/Account/google-login` | No |
| Account | GET | `/api/Account/profile` | Yes |
| Account | PUT | `/api/Account/UpdateProfile` | Yes |
| Account | POST | `/api/Account/change-password` | Yes |
| Account | POST | `/api/Account/forgot-password` | No |
| Account | POST | `/api/Account/reset-password` | No |
| Medical profile | POST | `/api/MedicalProfile/Create_MedicalProfile` | Yes |
| Medical profile | GET | `/api/MedicalProfile/get-profile` | Yes |
| Medical profile | PUT | `/api/MedicalProfile/update-profile` | Yes |
| Allergies | POST | `/api/Allergies/allergies` | No |
| Allergies | GET | `/api/Allergies/Get-allergies` | No |
| Allergies | PUT | `/api/Allergies/allergies/{id:guid}` | No |
| Allergies | DELETE | `/api/Allergies/allergies/{id:guid}` | No |
| Medications | POST | `/api/Medications/medications` | No |
| Medications | GET | `/api/Medications/Get-medications` | No |
| Medications | PUT | `/api/Medications/medications/{id:guid}` | No |
| Medications | DELETE | `/api/Medications/medications/{id:guid}` | No |
| Chronic diseases | POST | `/api/ChornicDiseases/chronic-diseases` | No |
| Chronic diseases | GET | `/api/ChornicDiseases/Get-chronic-diseases` | No |
| Chronic diseases | PUT | `/api/ChornicDiseases/chronic-diseases/{id:guid}` | No |
| Chronic diseases | DELETE | `/api/ChornicDiseases/chronic-diseases/{id:guid}` | No |
| Medical history | POST | `/api/MedicalHostory/medical-history` | No |
| Medical history | GET | `/api/MedicalHostory/Get-medical-history` | No |
| Medical history | PUT | `/api/MedicalHostory/medical-history/{id:guid}` | No |
| Medical history | DELETE | `/api/MedicalHostory/medical-history/{id:guid}` | No |
| SOS alerts | POST | `/api/Alerts/send-sos` | Yes |
| Devices | — | No device-management routes are implemented. | — |

The chronic-disease and medical-history route segments preserve the controller names’ existing spelling.

## SOS flow

`POST /api/Alerts/send-sos` requires a JWT. The API takes the user ID from the authenticated principal, requires a device ID and coordinates, checks latitude and longitude ranges, and verifies that the device belongs to that user. It saves the alert and a `Pending` `AlertNotificationOutbox` row in the same DbContext save, then returns HTTP 202. No background worker reads the outbox or sends SMS/email notifications; the response means the alert was recorded and queued, not delivered.

## Simulating the hardware

The standalone .NET 8 simulator talks to the API over HTTP only. It can register/sign in a test account, keep the JWT in memory, and send SOS requests. Set the API URL, email, password, and an existing device ID with command-line options or environment variables:

```powershell
$env:SMARTBLIND_API_URL = "http://localhost:8080"
$env:SMARTBLIND_EMAIL = "simulator@example.test"
$env:SMARTBLIND_PASSWORD = "ExamplePass1!"
$env:SMARTBLIND_DEVICE_ID = "<pre-provisioned-device-guid>"
```

In another terminal, with the API's database and JWT settings configured and migrations applied, start the API as described above. Then run the simulator from the repository root:

```powershell
dotnet run --project .\SmartBlindSystem.DeviceSimulator\SmartBlindSystem.DeviceSimulator.csproj -- register --name "Simulator User"
dotnet run --project .\SmartBlindSystem.DeviceSimulator\SmartBlindSystem.DeviceSimulator.csproj -- signin
dotnet run --project .\SmartBlindSystem.DeviceSimulator\SmartBlindSystem.DeviceSimulator.csproj -- setup
dotnet run --project .\SmartBlindSystem.DeviceSimulator\SmartBlindSystem.DeviceSimulator.csproj -- sos --seed 42
```

The simulator prints the authenticated user ID after registration/sign-in; the configured device must already exist and have that user as its owner. The API has no device enrollment or lookup route, so the simulator cannot create a device on an empty database. It also has no location, heartbeat, or status endpoint; the corresponding simulator commands report that limitation without sending requests. The simulator re-signs in when its in-memory JWT is near expiry because the API does not expose a token-refresh endpoint. Use `--help` for negative-test modes, including missing authorization, malformed IDs, invalid coordinates, empty descriptions, and rapid repeated SOS requests. `--seed` makes generated coordinate drift repeatable.

The REST Client examples for registration, sign-in, manual device-ID configuration, and SOS are in `Smart_Blind_System/requests.http`.

## Visual simulator

The browser simulator is a static page at `SmartBlindSystem.SimulatorWeb/index.html`. Configure the API to use a local development database and apply its migrations as described in [Getting started](#getting-started). In one terminal, run the API with its HTTP launch profile:

```powershell
$env:PORT = "5192"
dotnet run --project .\Smart_Blind_System\Smart_Blind_System.API.csproj --launch-profile http
```

In another terminal, serve the page from the repository root:

```powershell
Set-Location .\SmartBlindSystem.SimulatorWeb
python -m http.server 5500
```

Open [http://localhost:5500/index.html](http://localhost:5500/index.html). Register a disposable account using a password that meets the current policy, sign in, then enter a device ID already owned by that account and send an SOS. The API has no device list or registration endpoint, so a device must already exist in the local database. In Development, the API permits browser requests only from `http://localhost:5500`.

## Running tests

From the repository root:

```powershell
dotnet test .\Smart_Blind_System\Smart_Blind_System.sln
```

The current tests cover JWT expiration parsing, shared password validation, AutoMapper configuration and medication mapping, medication inclusion in the profile specification, and SOS persistence, authorization, device ownership, and input validation. They use EF Core InMemory for SOS and do not replace testing against SQL Server.

## Docker

The root `Dockerfile` builds from the repository root. No `docker-compose.yml` is present. Build the API image with:

```powershell
docker build -f .\Dockerfile -t smartblind-system .
```

The container listens on HTTP port 8080. Set the SQL Server and JWT configuration before running it; the database must already be available and migrated:

```powershell
docker run --rm -p 8080:8080 `
  -e "PORT=8080" `
  -e "ConnectionStrings__DefaultConnection=Server=host.docker.internal,14330;Database=SmartBlindSystem;User Id=sa;Password=<your-local-password>;TrustServerCertificate=True" `
  -e "JWT__Key=<your-random-key>" `
  -e "JWT__Issuer=SmartBlindSystem.Local" `
  -e "JWT__ValidAudience=SmartBlindSystem.Local" `
  -e "JWT__DurationInDays=30" `
  smartblind-system
```

For SMTP or Google sign-in in the container, pass the corresponding environment variables from your local secret store. Do not put real credentials in this file or in source control.

## Roadmap

- Implement an outbox worker and a notification provider for SOS alerts.
- Implement device registration/management and smart-glasses detection if those hardware features are added.
- Add authorization to medical-data endpoints, rate limiting, account lockout settings, and HTTPS enforcement.
- Add deployment-specific configuration and operational health/monitoring endpoints.

## License and contact

<!-- TODO: Add a license and contact details when they are available. -->
