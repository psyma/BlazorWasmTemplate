# Blazor WASM Full-Stack Template

A reusable .NET 10 Blazor WebAssembly template with MudBlazor, Tailwind CSS, JWT authentication, and Entity Framework Core.

## Features

- .NET 10 and ASP.NET Core Web API
- Blazor WebAssembly
- MudBlazor and Tailwind CSS
- ASP.NET Core Identity
- JWT authentication with access and refresh tokens
- Role-based authorization
- User registration, login, and password reset
- Optional Google OAuth authentication
- SMTP email services
- API rate limiting
- Multiple database providers

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js and npm](https://nodejs.org/)
- Entity Framework Core CLI
- Supported database server (not required for SQLite)

Install the EF Core CLI:

```bash
dotnet tool install --global dotnet-ef --version "10.*"
```

## Template Installation

```bash
curl -fsSL https://gist.githubusercontent.com/psyma/7d652ab26eb6bbb8652033f0bd41ac2f/raw | bash
```

Verify the installation:

```bash
dotnet new list BlazorWasmTemplate
```

## Create a Project

```bash
dotnet new BlazorWasmTemplate -n MyApplication
```

### Available Parameters

| Parameter             | Options                              | Default    |
| --------------------- | ------------------------------------ | ---------- |
| `--Database`          | SqlServer, PostgreSQL, MySQL, SQLite | PostgreSQL |
| `--IncludeGoogleAuth` | true, false                          | false      |

Example with SQLite and Google authentication:

```bash
dotnet new BlazorWasmTemplate \
    -n MyApplication \
    --Database SQLite \
    --IncludeGoogleAuth true
```

View all available parameters:

```bash
dotnet new BlazorWasmTemplate --help
```

## Getting Started

### 1. Restore Dependencies

```bash
cd MyApplication
dotnet restore
dotnet build
```

### 2. Configure the Server

Update the Server project's `appsettings.json` with your application settings.
IMPORTANT: AdminCredential RoleId must match the RoleArray Id of ADMINISTRATOR

| Section             | Purpose                       |
| ------------------- | ----------------------------- |
| `ConnectionStrings` | Database connection           |
| `AdminCredential`   | Initial administrator account |
| `RoleArray`         | Default application roles     |
| `JwtSettings`       | JWT authentication            |
| `EmailSettings`     | SMTP configuration            |
| `GoogleSettings`    | Google OAuth, if enabled      |

Generate a unique JWT signing key:

```bash
openssl rand -hex 32
```

### 3. Initialize the Database

Navigate to the Server directory:

```bash
cd MyApplication.Server
```

Create and apply the initial migration:

```bash
dotnet ef migrations add Initial
dotnet ef database update
```

**This step is required before running the application for the first time.**

### 4. Install Frontend Dependencies

From the solution root directory:

```bash
cd MyApplication.Client
npm install
```

### 5. Start the Application

Open three separate terminals from the solution root directory.

**Terminal 1 — CSS Watcher**

```bash
cd MyApplication.Client
npm run watch-css
```

**Terminal 2 — JavaScript Watcher**

```bash
cd MyApplication.Client
npm run watch-js
```

**Terminal 3 — ASP.NET Core Server (Optional: you might be using an IDE e.g JetBrains Rider or Visual Studio)**

```bash
cd MyApplication.Server
dotnet watch run
```

Keep all three terminals running during development.

Open the application using the URL displayed in the server terminal.

## Database Management

Run all EF Core commands from the Server directory.

| Command                                  | Description                           |
| ---------------------------------------- | ------------------------------------- |
| `dotnet ef migrations add Initial`       | Create the initial migration          |
| `dotnet ef migrations add MigrationName` | Create a new migration                |
| `dotnet ef database update`              | Apply pending migrations              |
| `dotnet ef migrations remove`            | Remove the latest unapplied migration |
| `dotnet ef migrations list`              | List migrations                       |

## Google OAuth

If Google authentication is enabled, create OAuth credentials through the [Google Cloud Console](https://console.cloud.google.com/) and configure `GoogleSettings` in `appsettings.json`.

Register the authorized redirect URI:

```
https://localhost:7049/login/check-google
```

Adjust the hostname and port to match your application.

## Security

**IMPORTANT: Add sensitive `appsettings.json` files to `.gitignore` before committing your application.**

```gitignore
# Sensitive configuration
**/appsettings.json
**/appsettings.Development.json
**/appsettings.Production.json
**/appsettings.Local.json

# Environment variables
.env
.env.*

# Frontend dependencies
**/node_modules/

# Database files
*.db
*.db-shm
*.db-wal

# Certificates and private keys
*.pfx
*.key

# Build artifacts
**/bin/
**/obj/
**/publish/

# Logs
**/Logs/
*.log
```

- Never commit passwords, JWT secrets, database credentials, or OAuth secrets.
- Use ASP.NET Core User Secrets or environment variables for sensitive configuration.
- Never store sensitive credentials in the Client project.
- Keep a sanitized configuration example for other developers.
- Retain only a sanitized `appsettings.json` in the original template repository.

## Template Maintenance

| Command                                  | Description                      |
| ---------------------------------------- | -------------------------------- |
| `dotnet new install . --force`           | Reinstall the updated template   |
| `dotnet new uninstall`                   | List installed template packages |
| `dotnet new uninstall /path/to/template` | Uninstall the template           |
| `dotnet new BlazorWasmTemplate --help`   | Display available parameters     |

The template configuration is located in `.template.config/template.json`.

Template updates only affect newly generated applications.

## Documentation

- [.NET 10](https://dotnet.microsoft.com/)
- [ASP.NET Core](https://learn.microsoft.com/aspnet/core/)
- [Blazor](https://learn.microsoft.com/aspnet/core/blazor/)
- [MudBlazor](https://mudblazor.com/)
- [Tailwind CSS](https://tailwindcss.com/docs)
- [Entity Framework Core](https://learn.microsoft.com/ef/core/)

## Author

Rickben Anthony Gimeda
