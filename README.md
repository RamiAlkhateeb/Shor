# Musa3da ( help in Arabic )



## Description
The core engine of the Musa3da platform. This is a robust, scalable RESTful API built with .NET 8 that manages authentication, provider profiles, and the bridge between the web and the Telegram Bot.

## Key Features
Unified Auth System: Secure registration and login using Mobile Number and Password with JWT Authentication.

Dual-Role Management: Built-in logic for Providers (profile management) and Admins (activation and oversight).

Telegram Bot Integration: A fully integrated background service using the Telegram.Bot library, allowing seekers to search for providers via chat.

Clean Architecture: Organised into Domain, Application, and Infrastructure layers for high maintainability.

## Tech Stack
Framework: ASP.NET Core 9
Database: Postgresql via Entity Framework Core

Security: BCrypt.Net for password hashing and JWT for session management

Integration: Telegram Bot API



## Installation

Before running the API, set secrets outside source control:

```console
dotnet user-secrets set "Jwt:Key" "replace-with-a-random-key-of-at-least-32-characters" --project GC.API/API.csproj
dotnet user-secrets set "GoogleCalendar:ClientId" "..." --project GC.API/API.csproj
dotnet user-secrets set "GoogleCalendar:ClientSecret" "..." --project GC.API/API.csproj
dotnet user-secrets set "Telegram:BotToken" "..." --project GC.API/API.csproj
```

The Google OAuth redirect URL is `https://localhost:7143/api/calendar/callback` in development.

```console
dotnet resotre

```

## Build the Tool from source

You can build and package the tool using the following commands. The instructions assume that you are in the root of the repository.

```console
dotnet build
```
