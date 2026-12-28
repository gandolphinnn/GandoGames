# API Azure Functions

Aprire `api.slnx` e avviare il profilo api con F5. In alternativa, eseguire `npm run start-api` dalla radice del repository. Entrambi avviano Azure Functions su `http://localhost:1213` con le origini CORS definite in `Program.cs` (`allowedOrigins`). In sviluppo sono abilitati anche `http://localhost:1212` e `http://127.0.0.1:1212`. Per usare questa configurazione su Azure, evitare una seconda configurazione CORS a livello di piattaforma.
In sviluppo Angular inoltra le richieste da `http://localhost:1212/api/**` alla porta 1213. Il frontend usa il percorso relativo `/api`.
Il progetto usa .NET 10 e C# 15. Per compilare serve un SDK con compilatore C# 15 (qui SDK 11).

- GET /api/alive restituisce `{"status":"alive"}` anche senza PlayFab e SignalR.
- POST /api/auth/login accetta `term` (username o email) e `password`.
- POST /api/auth/register accetta `username`, `email` e `password`.
- POST /api/auth/guestLogin accetta `customId` e crea l’ospite al primo accesso.
- POST /api/auth/provider accetta `provider: "google"`, `idToken` e l’opzione `register`.
  La creazione di un account è abilitata solo con `register: true`.
- GET /api/auth/check richiede `Authorization: Bearer <sessionTicket>` e restituisce il profilo privato.
  Un ticket assente o scaduto produce HTTP 401 e `{"error":"SessionExpired"}`.

Le quattro POST restituiscono `{ player, sessionTicket }`. Per provare i flussi senza
creare account eseguire `dotnet test api/api.slnx` dalla radice del repository.
Il progetto MSTest `Api.Tests` è disponibile in Esplora test di Visual Studio e sostituisce il trasporto HTTP di PlayFab con risposte simulate.

Configurare in local.settings.json, sotto Values, FUNCTIONS_WORKER_RUNTIME=dotnet-isolated,
AzureWebJobsStorage=UseDevelopmentStorage=true, PLAYFAB_TITLE_ID e PLAYFAB_SECRET_KEY.
Per le notifiche su gameHub e la negoziazione configurare AzureSignalRConnectionString.
Con UseDevelopmentStorage=true avviare Azurite prima di usare stanze, amicizie e giochi.
Le modifiche concorrenti sono serializzate con lease nel contenitore Blob room-locks.
Senza AzureWebJobsStorage il blocco vale solo nel processo corrente.
Per provare i lease con Azurite locale impostare GANDOGAMES_TEST_AZURITE=1 prima di eseguire i test.
Non versionare le credenziali.

## Autorizzazioni

Conservare la chiave role nei dati **ReadOnly** PlayFab del giocatore. I valori riconosciuti
sono admin e moderator. Prima del passaggio in produzione verificare gli account autorizzati
e assegnare i ruoli lato server. I vecchi dati UserData non concedono privilegi.
Un amministratore può accedere anche alle funzioni riservate ai moderatori.

## Sviluppo

Definire i contratti pubblici in src/model e registrare metodo, percorso, nome e tipi in
src/Endpoint.cs. Tutti i 32 contratti HTTP hanno una funzione corrispondente.
Profilo, amicizie, stanze, chat, giochi, moderazione e negoziazione SignalR richiedono un ticket.
Per leggere lo stato di gioco usare QUERY /api/game/state con un body JSON contenente gameId e,
per Poker e Pankov, roomId. Mastermind usa gli oggetti PlayFab del singolo giocatore.
Solo i metodi decorati con Function vengono esposti. Usare `[AuthRequired]` per le funzioni protette e `[AuthRequired(PlayerRole.Moderator)]` per la moderazione. Senza attributo la funzione è pubblica.
Il middleware verifica sessione e permessi prima di invocare la funzione e gestisce errori e risposte JSON.
Per le richieste con body aggiungere `[FromBody]` al parametro DTO dopo `HttpRequestData`.
Restituire direttamente il DTO o `Task<T>`. Il worker passa il `CancellationToken` alla funzione.
I parametri di percorso e query restano disponibili nella richiesta HTTP.
I servizi scoped condividono il PlayerContext per la singola invocazione.

Dalla radice del repository eseguire `npm run generate:api` per rigenerare
`site/lib/generated/index.ts`. Importare API e i tipi da quel modulo.
Il generatore in `api/tools/Contracts` compila i modelli in un progetto separato e legge i metadati con reflection.
Le date nel JSON sono stringhe ISO. Nel frontend l’alias `@gandogames/shared/dto` punta al modulo generato.

## Route generate

Il generatore Roslyn in `api/tools/RoutesGenerator` crea Routes durante la compilazione.
In src/Endpoint.cs dichiarare il campo pubblico statico di tipo Endpoint con
nome, metodo e percorso espressi come stringhe costanti nel costruttore.
Per esempio, per AuthCheck usare Routes.AuthCheck.Name in Function e
Routes.AuthCheck.Method e Routes.AuthCheck.Path in HttpTrigger.
Il test HttpContractTests confronta i tipi di richiesta e risposta delle funzioni con i contratti dichiarati.

Il progetto usa functions.metadata ricavato dagli attributi compilati perché
i generatori Roslyn nello stesso passaggio non vedono i sorgenti prodotti dagli altri.
La generazione TypeScript rimane manuale.
