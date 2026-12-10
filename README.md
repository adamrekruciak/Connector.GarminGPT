# GarminGPT

Connects Garmin Connect training data with OpenAI.
Currently the app reads your recent activities through the
[Garmin Connect Personal API](https://developer.garmin.com/gc-developer-program/personal/personal-api)
and shows them in a Vue dashboard. The OpenAI part is not implemented yet.

| Folder      | Stack                                                         |
| ----------- | ------------------------------------------------------------- |
| `backend/`  | ASP.NET Core 10 Web API (`Connector.GarminGPT.Api`)          |
| `frontend/` | Vue 3, TypeScript, Vite, PrimeVue, Tailwind CSS, TanStack Query |

## Requirements

- .NET SDK 10
- Node.js 22+ and npm
- A Garmin Connect personal API key (Garmin Connect web → Settings → Personal API Key)

## Configuration

The API key is a secret: never put it in `appsettings*.json`. Store it with user secrets:

```powershell
dotnet user-secrets set "Garmin:ApiKey" "<your-api-key>" --project backend/Connector.GarminGPT.Api
```

or set the `Garmin__ApiKey` environment variable. The API refuses to start without it.

| Setting          | Default                                   |
| ---------------- | ----------------------------------------- |
| `Garmin:ApiKey`  | — (required)                              |
| `Garmin:BaseUrl` | `https://personal.connectapi.garmin.com/` |
| `Garmin:Timeout` | `00:00:30`                                |

## Running locally

Backend (http://localhost:5250):

```powershell
dotnet run --project backend/Connector.GarminGPT.Api --launch-profile http
```

Frontend (Vite proxies `/api` to the backend):

```powershell
npm --prefix frontend install
```

```powershell
npm --prefix frontend run dev
```

## API

- `GET /api/garmin/activities?start=0&limit=20` returns the newest activities (`limit` 1–100).
- `GET /api/garmin/activities/{id}` returns one activity with its summary, laps
  (read from the original FIT file) and time in heart-rate zones.

Errors use RFC 7807 problem details: `400` for invalid input, `404` when Garmin
does not know the activity, `502` when Garmin is unavailable or rejects the key.

In the dashboard, **Kopiuj do czatu** on an activity card builds a plain-text
training report (summary, laps, heart-rate zones and your own notes) ready to
paste into a ChatGPT conversation.

The API has no authentication yet, so this endpoint is only served in the
`Development` environment.

## Commits

The repository uses Conventional Commits via commitizen: `npm run commit` in the repository root.
