# Migrazione dell’API in C#

## Obiettivo

Mantenere gli URL pubblici sotto `/api` e i trigger HTTP di Azure Functions. Usare un worker .NET isolato con tre responsabilità distinte: le Function traducono HTTP in chiamate applicative, i servizi applicano le regole di stanze e partite, gli adattatori comunicano con PlayFab, SignalR e Azure Storage. Il timer di pulizia resta un ingresso separato. Questa divisione permette anche un futuro passaggio ad ASP.NET Core. [Worker .NET isolato](https://learn.microsoft.com/azure/azure-functions/dotnet-isolated-process-guide)

## Dal contratto C# al client TypeScript

1. Definire request e response come `record` C#. Per ogni Function dichiarare metodo, route, parametri, autenticazione, risposte ed errori. Usare identificatori stabili come `auth_login` e `rooms_join`. Esportare il documento OpenAPI durante la build. Swagger UI può renderlo consultabile agli sviluppatori. [OpenAPI per Azure Functions](https://learn.microsoft.com/azure/azure-functions/openapi-apim-integrate-visual-studio?tabs=isolated-process)
2. Generare da quel documento un modulo TypeScript indipendente dal framework. Deve contenere i tipi **e** i valori usati durante l’esecuzione: per esempio, `API.rooms.join` conserva metodo e percorso. Per i tipi si può usare `openapi-typescript`; un piccolo generatore dei descrittori può associare ogni operazione ai tipi generati. Entrambe le uscite devono derivare dallo stesso documento. [Contratto corrente](shared/dto/endpoints.ts) · [openapi-typescript](https://openapi-ts.dev/introduction)
3. Conservare nel trasporto la gestione di ticket Bearer, errori e host di fallback. Verificare che un retry dopo una risposta persa non duplichi una mossa. Confrontare il JSON reale: nomi camelCase, enum stringa, date, campi opzionali o nulli, risposte vuote e corpo degli errori. [Client attuale](site/src/app/services/backend.service.ts)
4. Definire separatamente i payload degli eventi SignalR e verificarli su entrambi i client. Per i valori oggi condivisi a runtime, decidere chi li aggiorna. Un endpoint catalogo può esporre limiti dei giocatori, categoria e supporto ai bot. Icone, traduzioni e componenti restano nel registro della UI. [Configurazione giochi](shared/dto/game_config.ts)

### Compatibilità di QUERY

Il client usa `QUERY` con un corpo JSON per letture come `game/state`. OpenAPI 3.2 prevede questo verbo, mentre il generatore TypeScript indicato documenta il supporto per 3.0 e 3.1. Per questo caso proporre `GET /api/game/state?gameId=…&roomId=…`, mantenendo temporaneamente la vecchia route con il suo verbo per i client distribuiti. Inventariare anche le altre letture `QUERY` e provare generazione e chiamata reale prima di scegliere una convenzione definitiva. [Specifica OpenAPI](https://spec.openapis.org/oas/v3.2)

## Ordine di migrazione e verifica

| Fase | Criterio di completamento |
|---|---|
| Function App C# in anteprima | Il sito Angular chiama `alive`, accede con `auth/login` e recupera la sessione dopo un refresh con `auth/check`. Un ticket scaduto produce lo stesso errore previsto dal client. |
| Stanze e partite | Due client entrano nella stessa stanza, eseguono azioni e ricevono il proprio stato pubblico via SignalR. Testare scritture concorrenti, reset single-player e multiplayer, uscita durante un turno e riconnessione. |
| Servizi rimanenti | Portare profilo, amici, moderazione, chat, negoziazione SignalR e timer. Durante la convivenza assegnare il timer a una sola app per ambiente. |
| Rilascio | In CI rigenerare il contratto, rilevare differenze inattese, compilare il frontend e confrontare risposte HTTP reali con lo schema. Provare in staging con dati di test, quindi commutare il backend mantenendo disponibile il precedente finché il formato persistito resta compatibile. |

La migrazione del client può procedere indipendentemente usando lo stesso contratto pubblico. [Guida React](FRONTEND-REACT-MIGRATION.md)
