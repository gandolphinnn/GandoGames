# GandoGames

Hobby multiplayer web app for playing games with friends. [Play GandoGames](https://www.gandogames.org/).

| Layer | Technology |
|---|---|
| Frontend | Angular 22, Ionic 9, SCSS |
| API | Azure Functions v4, .NET 10 isolated |
| Auth and persistence | PlayFab |
| Real-time updates | Azure SignalR Service |
| Site hosting | Azure Static Web Apps |

## Games

| ID | Game | Mode | Players |
|---|---|---|---|
| `mastermind` | Mastermind | Single-player | 1 |
| `pankov` | Pankov | Room, with bot support | 2–6 |
| `poker` | Texas Hold'em | Room | 2–8 |

The shared configuration lives in [GameOptions](api/Api.Common/Models/Game.cs). Both room and single-player pages use `GameShellComponent` to mount the component from the [frontend registry](site/lib/game-registry.ts). The backend constructs the corresponding game through `GameService`.

## Local development

Install Node.js 22, .NET SDK 11, the .NET 10 runtime and Azure Functions Core Tools v4.

```sh
dotnet restore api/GandoGames.slnx
npm ci --prefix site
```

For PlayFab and SignalR, sign in with `az login` and run `npm run fetch-secrets` from the repository root. See the [API guide](api/README.md) for manual setup. Without local settings the build uses [local.settings.sample.json](api/Api.Http/local.settings.sample.json) to start the worker. Run `npm run generate:api` after changing the contracts.

From the repository root, run these commands in separate terminals:

```sh
npm run start-api
npm run start-site
```

Open [http://localhost:1212](http://localhost:1212). The local Functions host listens on port 1213 and allows CORS from `http://localhost:1212`. The Angular proxy also forwards `/api` to this host.

## Tests

```sh
dotnet test api/Api.Tests
npm test --prefix site
```

The API unit tests use MSTest. The site unit tests use ChromeHeadless. Site browser tests run through Playwright with `npm run test:e2e --prefix site`.

## Project documentation

- [Repository structure](.docs/STRUCTURE.md)
- [Architecture and data flow](.docs/ARCHITECTURE.md)
- [Client routes](.docs/ROUTES.md)
- [Adding a multiplayer game](.claude/skills/new-game/SKILL.md)

## Deployment

- **Production** — pushes to `master` affecting `site/**` deploy the site to Azure Static Web Apps. Pushes affecting `api/**` deploy the API to `GandoGamesApi`.
- **Staging** — pushes to `staging` affecting `site/**` deploy the site to the Static Web Apps `staging` environment.
- **PR previews** — PRs to `develop` run checks for both packages and provision an ephemeral Function App and a Static Web Apps preview. The preview workflow posts the URLs to the PR and tears down the resources when the PR closes. PRs to `master` affecting `site/**` have a separate site preview.

The three production and staging deploy workflows support manual dispatch.
