# Program Registration

Program Registration is a Next.js app with an ASP.NET Core backend host. The frontend builds as a static export, and the backend serves the exported assets from `backend/wwwroot`.

## Prerequisites

- Node.js 20 or newer
- .NET 8 SDK
- A Supabase project with the values from `.env.example`

## Setup

1. Copy `.env.example` to `.env`.
2. Fill in the Supabase URL, anon key, service role key, and callback URLs.
3. If you want the backend to call Supabase directly, set `backend/appsettings.json` values for `Supabase:Url` and `Supabase:AnonKey`.

## Run locally

### Frontend development

```bash
npm install
npm run dev
```

This starts the Next.js app on `http://localhost:3000`.

### Backend host

```bash
dotnet run --project backend/ProgramRegistration.Backend.csproj
```

This starts the ASP.NET Core host on `http://localhost:5005` and `https://localhost:5006`.

## Build for the backend host

```bash
npm run build
```

This command runs the Next.js production build, exports the site into `out/`, and copies the export into `backend/wwwroot`.

## Validation

```bash
npm run typecheck
npm run lint
npm run build
dotnet build backend/ProgramRegistration.Backend.csproj
```

## Notes

- Supabase native auth is still used for sign-in, sign-up, magic links, OAuth, and session handling.
- The backend owns redirect policy and family profile API endpoints.
- Generated output under `out/`, `backend/bin/`, `backend/obj/`, and `backend/wwwroot/_next/` should not be committed.