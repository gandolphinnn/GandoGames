# GandoGames

Hobby multiplayer web app for playing games with friends. [Play GandoGames](https://www.gandogames.org/).

| Layer | Technology |
|---|---|
| Frontend | Angular 22, Ionic 9, SCSS |
| API | Azure Functions v4, TypeScript |
| Auth and persistence | PlayFab |
| Real-time updates | Azure SignalR Service |
| Site hosting | Azure Static Web Apps |

## Games

| ID | Game | Mode | Players |
|---|---|---|---|
| `mastermind` | Mastermind | Single-player | 1 |
| `pankov` | Pankov | Room, with bot support | 2–6 |
| `poker` | Texas Hold'em | Room | 2–8 |

The shared configuration lives in [game_config.ts](shared/dto/game_config.ts). Both room and single-player pages use `GameShellComponent` to mount the component from the [frontend registry](site/lib/game-registry.ts). The backend constructs the corresponding game through `Game.Factory`.

## Local development

Install Node.js 22 and Azure Functions Core Tools v4. From the repository root, install both packages:

```sh
npm ci --prefix api
npm ci --prefix site
```

Create `api/local.settings.json` with settings for a development PlayFab title and SignalR instance. Git ignores this file.

```json
{
  "IsEncrypted": false,
  "Values": {
    "FUNCTIONS_WORKER_RUNTIME": "node",
    "PLAYFAB_TITLE_ID": "YOUR_TITLE_ID",
    "PLAYFAB_SECRET_KEY": "YOUR_SECRET_KEY",
    "AzureSignalRConnectionString": "YOUR_SIGNALR_CONNECTION_STRING"
  }
}
```

Configure `AzureWebJobsStorage` for the timer-triggered cleaner and to enable Blob-backed room locks. For local SignalR, you can use the emulator connection string from [local.settings.sample.json](api/local.settings.sample.json) and adjust it to match your emulator.

From the repository root, run these commands in separate terminals:

```sh
npm run start-api
npm run start-site
```

Open [http://localhost:1212](http://localhost:1212). The local Functions host listens on port 1213 and allows CORS from `http://localhost:1212`. The Angular proxy also forwards `/api` to this host.

## Tests

```sh
npm test --prefix api
npm test --prefix site
```

The API unit tests use Jest. The site unit tests use ChromeHeadless. Site browser tests run through Playwright with `npm run test:e2e --prefix site`.

## Project documentation

- [Repository structure](.docs/STRUCTURE.md)
- [Architecture and data flow](.docs/ARCHITECTURE.md)
- [Client routes](.docs/ROUTES.md)
- [Adding a multiplayer game](.claude/skills/new-game/SKILL.md)

## Deployment

- **Production** — pushes to `master` affecting `site/**` deploy the site to Azure Static Web Apps. Pushes affecting `api/**` deploy the API to `GandoGamesApi`.
- **Staging** — pushes to `staging` affecting `site/**` deploy the site to the Static Web Apps `staging` environment.
- **PR previews** — PRs to `develop` run checks for both packages and provision an ephemeral Function App and a Static Web Apps preview. The preview workflow posts the URLs to the PR and tears down the resources when the PR closes. PRs to `master` affecting `site/**` have a separate site preview.

The three production and staging deploy workflows support manual dispatch. For a change confined to `shared/**`, dispatch the relevant deploy workflows manually because their push filters only cover the package directories.
