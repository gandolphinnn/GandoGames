---
name: new-game
description: Scaffold a complete new multiplayer game into the GandoGames project (frontend + backend + shared types). Invoke with the game name as the argument.
---

# New Game Scaffold

Scaffold a complete new multiplayer game called **$ARGUMENTS** into the GandoGames monorepo (frontend + backend + shared types).

---

## Step 1 — Read the architecture

Read every file listed below before asking the user anything or generating any code. These give you the conventions, patterns, and exact shapes to follow.

- Read `.docs/STRUCTURE.md`, `.docs/ARCHITECTURE.md` and `.docs/ROUTES.md`.
- Use `shared/games/pankov.ts`, `api/src/games/pankov/pankov.ts` and `site/lib/games/pankov/pankov-game.component.ts` as a reference for a room game.
- Read `shared/dto/game_config.ts`, `api/src/games/game.ts`, `api/src/games/index.ts`, `site/lib/game-registry.ts` and `site/src/app/components/game-shell/game-shell.component.ts` for the integration contracts.

---

## Step 2 — Gather requirements

### 2.1 Check for an existing GitHub proposal issue

Before asking the user anything, check whether this game was already proposed via the `/propose` workflow (which opens an issue titled `NEW GAME - <gameName>`). Run:

```bash
gh issue list --search "NEW GAME - $ARGUMENTS" --state all --json number,title,body,url
```

Find an issue whose title matches `NEW GAME - $ARGUMENTS` exactly (case-insensitive).

- **If a matching issue exists**, fetch its body and use it as the source of truth for the game. The body follows the `/propose` template with these sections: `## Overview`, `## Players`, `## Setup`, `## Rules`, `## Win Condition`, `## Notes`. Map them onto the requirements below:
  - **Min / max players** ← `## Players`
  - **Win condition** ← `## Win Condition`
  - **Game phases / actions / player state / hidden information / round result** ← derive from `## Setup`, `## Rules`, and `## Notes`
  - Tell the user you found the issue (print its URL) and present the requirements you derived from it. Only ask the user about the fields the issue does not make clear (typically phases, exact action payloads, hidden information, and round-result shape, since the prose rarely states them in those terms). Confirm before generating any files.

- **If no matching issue exists**, ask the user the questions in 2.2 instead.

### 2.2 Ask the user (only when there is no issue)

Ask the user these questions **before generating any files**. Do not guess or assume defaults.

1. **Min / max players** — How many players can join?
2. **Game phases** — What phases does the game cycle through? (e.g. `'turn-start' | 'result' | 'game-over'`)
3. **Player state** — What extra fields does each player have beyond `{ id, name }`?
4. **Actions** — What can a player do on their turn? What data does each action carry?
5. **Hidden information** — Is any state secret from other players?
6. **Win condition** — How does the game end? Who is the winner?
7. **Round result** — Is there a per-round result object to store and display? If so, what fields?

Wait for all answers before continuing.

---

## Step 3 — Implement the game

Use `<name>` for the lowercase ID and `<Name>` for PascalCase.

1. Define the game state and any game-specific player and action types in `shared/games/<name>.ts`. Use `GameState` from `@gandogames/shared/dto`. Include phases, turn data and results as needed.
2. Add the ID to `GameId` and an entry in `GAMES_CONFIG` in `shared/dto/game_config.ts`. Set `category: 'room'`, `minPlayers`, `maxPlayers` and `supportsBots`.
3. Implement `<Name>Game` in `api/src/games/<name>/<name>.ts`. Extend `Game<<Name>GameState>` and pass the game ID and state to the base constructor. Implement `initialize(players): void`, `getPublicState(requestingPlayerId)` and `action(player, action, data)`. Validate actions and turn order on the server. Keep private information out of public state.
4. Wire the game into `Game.Factory` in `api/src/games/index.ts`. Pass the typed state to the game's constructor, following the existing cases.
5. Implement a standalone component under `site/lib/games/<name>/` using the `gg-` prefix. Implement `GameComponent<<Name>GameState>` with the required signal inputs `gameState`, `loading` and `myPlayFabId`, plus `gameAction` and `playAgain` outputs. The shell handles initial state, SignalR updates and requests to the API. Reuse shared game widgets where applicable.
6. Add the entry to `GAME_REGISTRY` in `site/lib/game-registry.ts`. Import the component from its component file, spread the shared configuration, and provide `id`, `icon`, `title`, `description`, `component` and `tableVariant`. Add the title and description keys to `site/src/i18n/en.json` and `site/src/i18n/it.json`.

## Step 4 — Verify

From the repository root, build both packages:

```sh
npm run build --prefix api
npm run build --prefix site
```
