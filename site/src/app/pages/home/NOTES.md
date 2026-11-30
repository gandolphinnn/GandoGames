# Pagine di gioco

- `GamesComponent` è il catalogo pubblico in `pages/games/`. Collega i giochi per un solo giocatore a `/play/:gameId` e quelli in stanza a `/rooms/list` con il filtro del gioco.
- `PlayComponent` ospita `GameShellComponent` per il gioco in singolo.
- `RoomComponent` gestisce la vista della stanza, la chat per i partecipanti e le impostazioni di accesso per l’host in attesa. Mostra `RoomLobbyComponent` in attesa e `GameShellComponent` durante la partita. La lobby elenca i giocatori e permette di aprire la finestra degli inviti.
- `RoomListComponent` elenca le stanze e collega a `/rooms/new`. `RoomNewComponent` crea una stanza.
- `GameShellComponent` carica lo stato iniziale, riceve gli aggiornamenti via SignalR, monta il componente del gioco e inoltra azioni e richieste di reset a `GameService`.

Vedi anche le [route dell'applicazione](../../../../../.docs/ROUTES.md).
