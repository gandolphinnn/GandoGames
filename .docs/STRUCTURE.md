# Structure

| Path | Contents |
|---|---|
| `shared/dto/` | Endpoint definitions, request and response types, game configuration and shared constants |
| `shared/games/` | Game-specific state types and common card definitions |
| `site/src/app/` | Angular routes, pages, guards, services and shared application components |
| `site/lib/games/` | Standalone components for Mastermind, Pankov and Poker |
| `site/lib/common/` | Cards, chips and game-table widgets |
| `site/lib/game-registry.ts` | Component contract, registry, translation keys and table variants |
| `site/src/i18n/` | English and Italian translations |
| `api/src/functions/` | HTTP endpoints and the scheduled cleaner |
| `api/src/db/` | PlayFab authentication and persistence |
| `api/src/games/` | Base game contract, factory and server-side game logic |
| `api/src/lock.ts` | Per-room locking |
| `.github/workflows/` | Build, test and deployment workflows |

The shared DTO entry point is `@gandogames/shared/dto`. The wildcard `@gandogames/shared/*` maps to game-specific modules in `shared/games/`. The site also maps `@gandogames/lib/*` to `site/lib/`.

`api/src/index.ts` provides `registerPublicEndpoint` and `registerEndpoint` for endpoints declared in `shared/dto/endpoints.ts`. It also provides `registerBaseEndpoint` for lower-level handlers such as SignalR negotiation, and `registerTimeFunction` for timer triggers.

On the site, `BackendService` sends typed HTTP requests. `UserService`, `RoomService`, `GameService` and `FriendService` expose application operations. `SignalRService` manages the connection and publishes incoming events. `UrlService` builds navigation state, and `StorageService` wraps local storage.
