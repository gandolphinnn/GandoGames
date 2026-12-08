# Routes

[Application routes](../site/src/app/app.routes.ts) lazy-load standalone pages. `HomeComponent` provides the authenticated shell and loads [its child routes](../site/src/app/pages/home/home.routes.ts).

| Route | Access | Page |
|---|---|---|
| `/` | Public | Redirects to `/games` |
| `/about` | Public | Project information |
| `/games` | Public | Game catalog |
| `/login` | Signed out | Login |
| `/signup` | Signed out | Registration |
| `/profile` | Signed in | Profile, preferences, logout and account deletion |
| `/social` | Signed in | Friends and requests |
| `/rooms/list` | Signed in | Active and browsable rooms, with a game filter |
| `/rooms/new` | Signed in | Create a room |
| `/room/:roomId` | Signed in | Room lobby and chat, with the game mounted during play |
| `/play/:gameId` | Signed in | Single-player game |
| `/admin/rooms` | Admin | Room administration |
| `/admin/playground` | Admin | UI playground |

`authGuard` sends signed-out visitors to `/login?returnUrl=…`. `noAuthGuard` redirects signed-in visitors away from login and signup to `/games`. `adminGuard` also redirects signed-in non-admins to `/games`. The wildcard route redirects through `/` to `/games`.
