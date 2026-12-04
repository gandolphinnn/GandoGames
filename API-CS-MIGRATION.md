# Migrazione dell’API in C#

## PROBLEMA

Non ho ancora trovato una soluzione a come gestire tutte le costanti e le funzioni presenti in shared/games.
Per il momento la migrazione viene sospesa

## Obiettivo

Mantenere gli URL pubblici sotto `/api` e i trigger HTTP di Azure Functions. Usare un worker .NET isolato con tre responsabilità distinte: le Function traducono HTTP in chiamate applicative, i servizi applicano le regole di stanze e partite, gli adattatori comunicano con PlayFab, SignalR e Azure Storage. Il timer di pulizia resta un ingresso separato. Questa divisione permette anche un futuro passaggio ad ASP.NET Core. [Worker .NET isolato](https://learn.microsoft.com/azure/azure-functions/dotnet-isolated-process-guide)

## Dal contratto C# al client TypeScript

1. Per `alive` e `auth` modificare i record in [Contracts.cs](api-cs/Contracts.cs) e le annotazioni in [HttpFunctions.cs](api-cs/HttpFunctions.cs). Mantenere stabile l’operationId. Il documento OpenAPI espone obbligatorietà e valori ammessi dei campi.
2. Dalla radice del repository eseguire i comandi seguenti su Windows con PowerShell 7, .NET 10, Functions Core Tools v4 e Node 22. L’esportazione compila il progetto e avvia temporaneamente un host HTTP sulla porta 7186. La sola generazione può essere eseguita anche offline dopo aver installato le dipendenze.

   ```sh
   npm ci
   npm run export:api
   npm run generate:api
   ```

   Versionare [openapi.json](api-cs/openapi.json), i [tipi generati](shared/dto/generated/schema.ts) e i [descrittori runtime](shared/dto/generated/endpoints.ts). Il [registro pubblico](shared/dto/endpoints.ts) combina le operazioni generate con quelle ancora gestite da Node. Per esempio, `backend.call(API.auth.login, { body: { email, password } })` inferisce la risposta di successo. Quando si migra parte di un gruppo come `rooms`, unire le sue voci generate a quelle manuali dentro il gruppo. Il [workflow](.github/workflows/api-contract.yml) rigenera i file e compila API e sito.

3. Conservare nel trasporto la gestione di ticket Bearer, errori e host di fallback. Verificare che un retry dopo una risposta persa non duplichi una mossa. Confrontare il JSON reale: nomi camelCase, enum stringa, date, campi opzionali o nulli, risposte vuote e corpo degli errori. [Client attuale](site/src/app/services/backend.service.ts)
4. Definire separatamente i payload degli eventi SignalR e verificarli su entrambi i client. Per i valori oggi condivisi a runtime, decidere chi li aggiorna. Un endpoint catalogo può esporre limiti dei giocatori, categoria e supporto ai bot. Icone, traduzioni e componenti restano nel registro della UI. [Configurazione giochi](shared/dto/game_config.ts)

### Compatibilità di QUERY

Il client usa `QUERY` con un corpo JSON per letture come `game/state`. OpenAPI 3.2 prevede questo verbo, mentre il generatore TypeScript indicato documenta il supporto per 3.0 e 3.1. Per questo caso proporre `GET /api/game/state?gameId=…&roomId=…`, mantenendo temporaneamente la vecchia route con il suo verbo per i client distribuiti. Inventariare anche le altre letture `QUERY` e provare generazione e chiamata reale prima di scegliere una convenzione definitiva. [Specifica OpenAPI](https://spec.openapis.org/oas/v3.2)

## Copertura PlayFab verificata

Per la Function App usare il pacchetto ufficiale `PlayFabAllSDK`. GandoGames esegue il login attraverso le API Client e usa le API Server e Admin per le operazioni privilegiate. Il pacchetto completo include anche Authentication e Data. Nel progetto C# si può fissare la versione provata con `dotnet add package PlayFabAllSDK --version 1.231.260922`. [Pacchetto NuGet verificato](https://www.nuget.org/packages/PlayFabAllSDK/1.231.260922) · [SDK C# ufficiale](https://github.com/PlayFab/CSharpSDK)

Il 3 dicembre 2026 un progetto console temporaneo con SDK .NET 10.0.401 ha ripristinato il pacchetto, compilato i riferimenti alle cinque classi e verificato tramite reflection i 22 metodi asincroni elencati sotto. Nella tabella il suffisso comune `Async` è sottinteso. La prova verifica il binario distribuito e la compatibilità con il processo .NET. Autorizzazioni del titolo, binding Azure Functions e comportamento del servizio richiedono un test di integrazione.

| Classe C# | Operazioni usate dal progetto |
|---|---|
| `PlayFabClientInstanceAPI` | `LoginWithCustomID`, `LoginWithEmailAddress`, `RegisterPlayFabUser`, `UpdateUserTitleDisplayName` |
| `PlayFabServerInstanceAPI` | `AuthenticateSessionTicket`, `GetUserAccountInfo`, `GetUserData`, `UpdateUserData`, `GetTitleInternalData`, `SetTitleInternalData`, `AddFriend`, `RemoveFriend`, `GetFriendsList`, `SetFriendTags`, `CreateSharedGroup`, `GetSharedGroupData`, `UpdateSharedGroupData` |
| `PlayFabAdminInstanceAPI` | `GetUserAccountInfo`, `DeletePlayer` |
| `PlayFabAuthenticationInstanceAPI` | `GetEntityToken` |
| `PlayFabDataInstanceAPI` | `GetObjects`, `SetObjects` |

### Identità, token e persistenza

- **Sessione HTTP.** Conservare il ticket Bearer per la verifica tramite `AuthenticateSessionTicketAsync`. Ricavare dal risultato sia il PlayFab ID del giocatore sia l’ID entità di tipo `title_player_account`. Usare un contesto di autenticazione distinto per le operazioni Client di ogni giocatore, compreso l’aggiornamento del display name dopo il login guest. [Autenticazione attuale](api/src/db/auth.ts) · [Contesti di autenticazione C#](https://github.com/PlayFab/CSharpSDK/blob/master/PlayFabSDK/source/PlayFabAuthenticationContext.cs)
- **Mastermind.** Acquisire il token del titolo tramite `GetEntityTokenAsync` con la chiave server e un contesto dedicato al titolo. Passarlo alle operazioni Data, indirizzando la richiesta all’entità del giocatore e all’oggetto identificato dal game ID. Condividere il rinnovo in corso tra richieste concorrenti sullo stesso worker. Conservare il margine di scadenza attuale di 60 secondi e un solo nuovo tentativo dopo un rifiuto esplicito del token. Verificare anche la proprietà `Error` dei risultati SDK prima di usarne il contenuto. [Gestione token attuale](api/src/db/playerObjects.ts)
- **Stanze.** Mantenere i nomi dei SharedGroups e le chiavi usate da Node. Negli SharedGroups il valore è una stringa JSON, mentre negli oggetti del giocatore lo stato è un documento. Usare fixture distinte per entrambi i formati e confrontare anche date, campi nulli e proprietà specifiche dei giochi. Per Mastermind il codice segreto serve nello stato persistito e va escluso dalle risposte e dagli eventi fino a fine partita. [Adattatori di persistenza](api/src/db/playfabCtx.ts)
- **Concorrenza durante il passaggio.** Far usare alle due app lo stesso account Blob, container e nome del blob di lock. La lease deve coprire lettura, modifica e scrittura con le stesse chiavi per stanza e per partita singola. Eseguire una mossa da Node mentre C# gestisce un’uscita dalla stessa stanza e verificare lo stato finale da entrambi. [Lock attuali](api/src/lock.ts)

### Prima prova sul titolo di sviluppo

Usare due account di test e una Function App in anteprima. Accedere come A e B in parallelo e controllare che ciascun ticket risolva il giocatore corretto. Aprire con C# una partita Mastermind salvata da Node, inviare un tentativo e rileggerlo da Node. Ripetere dopo reset del worker e simulare un token rifiutato per verificare il rinnovo senza perdere il tentativo. Infine creare una stanza, unirsi dal secondo browser e confrontare le viste ricevute su SignalR. Questo prova insieme identità, permessi, compatibilità dei dati e possibilità di tornare al backend precedente.

## Ordine di migrazione e verifica

| Fase | Criterio di completamento |
|---|---|
| Function App C# in anteprima | Il sito Angular chiama `alive`, accede con `auth/login` e recupera la sessione dopo un refresh con `auth/check`. Un ticket scaduto produce lo stesso errore previsto dal client. |
| Stanze e partite | Due client entrano nella stessa stanza, eseguono azioni e ricevono il proprio stato pubblico via SignalR. Testare scritture concorrenti, reset single-player e multiplayer, uscita durante un turno e riconnessione. |
| Servizi rimanenti | Portare profilo, amici, moderazione, chat, negoziazione SignalR e timer. Durante la convivenza assegnare il timer a una sola app per ambiente. |
| Rilascio | In CI rigenerare il contratto, rilevare differenze inattese, compilare il frontend e confrontare risposte HTTP reali con lo schema. Provare in staging con dati di test, quindi commutare il backend mantenendo disponibile il precedente finché il formato persistito resta compatibile. |

Il sito Angular esistente è il client di riferimento per i test di compatibilità.

## Primo progetto eseguibile

Il progetto [api-cs](api-cs/api-cs.csproj) implementa `GET /api/alive`, `POST /api/auth/login`, `POST /api/auth/register`, `POST /api/auth/guestLogin` e `GET /api/auth/check`. I DTO sono in [Contracts.cs](api-cs/Contracts.cs). Le Function dichiarano anche i contratti OpenAPI. Il client Angular e il deploy continuano a usare il backend TypeScript.

Per avviarlo in parallelo installare .NET 10 SDK e Azure Functions Core Tools v4. Da `api-cs`, creare `local.settings.json` a partire da `local.settings.sample.json` e compilare i valori PlayFab del titolo di sviluppo. Avviare Azurite se si usa `UseDevelopmentStorage=true`, quindi eseguire:

```sh
dotnet build
func start --port 7072
```

La porta 7072 lascia disponibile la 7071 per Node. Il documento OpenAPI è esposto da `/api/openapi/v3.json` e la UI da `/api/swagger/ui`. Per `auth/check` inviare il ticket restituito dal login nell’header `Authorization: Bearer <sessionTicket>`.
