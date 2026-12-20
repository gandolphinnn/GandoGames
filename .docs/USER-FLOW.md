# USER FLOW

### Welcoming
User arrives in the root (https://www.gandogames.org/).
If a session cookie is detected, it will try to automatically log in, otherwise it will get the user device language to automatically translate the site.
They are welcomed by a short description of the site with links redirecting them to the games list, the login page or the about page.
If they are already logged in, the welcome page shows "Welcome back {displayName}" and no redirect to the login page
(THIS LAST FEATURES WILL BE IMPLEMENTED MUCH LATER) It should also show them some quick actions automatically tailored to them, like a list of their most played games to quickly search rooms for.

### Games list
On the top of the page there is the "spotlight" dynamic carousel where suggested actions are shown, such as:
- promoting newly released games
- suggesting the user to play with a friend who is online at the moment
- promoting games that are currently being played by many people

Then the games are listed grouped by category:
- multi-player (rooms)
- single-player (player vs the computer)
- live (played by multiple live players, the computer is there to assist)

A search bar and some filters allow the user to better find the proper game to play
Each card shows the game icon, title, description and a "play" button.
It will also have some kind of info describing the rooms total for that game or if a single-player game is already in progress.
The play button for a multi-player game opens a modal that lists all the rooms plus the button to create a new room.
For single-player and live games, it will redirect the player to the current game, if a game is already in progress, or it will start a new one.

### Auth
The login options are:
- login with username or email, and password
- login with provider: google, facebook, and apple (this will NOT automatically create an account if none is found)
- enter as guest
![Login example](./examples/login.png)

The signup options are:
- signup with username, email and password.
- signup with provider. If the provider identity is already linked to a GandoGames account, log in to that account.
![Signup example](./examples/signup.png)
The display name is prefilled with the username, if exists, or with a random combination of two words from a list.
It is not unique and be changed later from the profile page.

After loggin or signin up, the user is redirected to the return url.

### Profile page
In the profile page the user can:
- view their read-only username (if they have one)
- edit their display name (always present)
- change their preferences (language, theme, icon)
- add a missing login method
- notification preferences
- export their data (GDPR)
- delete their account
- log out

### Notification
In the profile page the user can choose which type of push notifications to receive
- a friend is online
- invite to play a game
- your turn to play
- GandoGames announcements (new game released, big updates, PSAs...)