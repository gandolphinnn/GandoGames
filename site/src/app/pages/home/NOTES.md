## COMPONENTS

- games
	lista di tutti i giochi con il redirect a 'play' per i singleplayer e a 'rooms' per i multiplayer
- play
	contiene il game-shell per i giochi singleplayer
- room
	contiene sempre la chat e permette l'apertura della 'access-modal'
	contiene la lobby o il game-shell, dipende dallo stato del gioco
- room-lobby
	elenca i giocatori e permette l'apertura della 'invite-modal'
- room-list
	elenca le stanze e permette il redirect a '/rooms/new'
- room-new
	crea una nuova stanza

- game-shell
	gestisce la ricezione di aggiornamenti sul gamestate e l'invio di actions
	crea il componente del gioco corrispondente