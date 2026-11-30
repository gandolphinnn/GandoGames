# Architecture

```mermaid
flowchart LR
    Shared["Shared DTOs and game types"] -.-> Site["Angular + Ionic"]
    Shared -.-> API["Azure Functions"]
    Site -->|"HTTP /api"| API
    API -->|"Authentication and persistence"| PlayFab["PlayFab"]
    API -->|"Events and group updates"| SignalR["Azure SignalR"]
    SignalR -->|"Real-time events"| Site
    API -->|"Per-room leases when configured"| Blob["Azure Blob Storage"]
```

The shared endpoint definitions in `shared/dto/endpoints.ts` describe request types, response types, methods and paths. Authentication endpoints return `{ player, sessionTicket }`. Authenticated requests send the ticket as `Authorization: Bearer …`, and the API resolves the caller through PlayFab.

`PlayfabCtx` stores room metadata and room game states in PlayFab SharedGroups. Single-player state is stored as PlayFab player entity objects. Room mutations registered on routes with a `{roomId}` parameter are serialized using Azure Blob leases when storage is configured, or an in-process lock in local development without storage.

Endpoint handlers queue SignalR messages through `InnerFunctionNotifier`. The site fetches the initial state over HTTP and receives subsequent updates via SignalR. Game state sent to a player comes from the game's `getPublicState` method.

`RoomComponent` shows the lobby while the room is waiting and hosts `GameShellComponent` during play. `PlayComponent` hosts the same shell for single-player games. The shell mounts the component from `GAME_REGISTRY`, supplies its inputs, and handles its game action and reset outputs through `GameService`.
