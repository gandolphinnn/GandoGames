- Push notifications
- Tab titles for every page
- Room list enhancement
	- Should clearly display that is filtering for a specific game.
	- The button to create a room should clearly display that it will create a specific game room, if it does.
	- Filters
		By games (dropdown combo)
		By players range
		By flags (like "canAddBot", "canPlayLocally", ecc...) (these flags are just ideas)
- Og meta tags
- Profile page enhancement
	The language and the icon should be saved in the proper fields of playfab
	Alert guest login that many functionalities are not available and that the profile could be deleted
	Export user info (GDPR)
	Ability to change display name
	Ability to change password
	Ability to convert a guest user to a logged one
- Game statistics
- Admin tabs
	Labels: CRUD on all labels in multiple languages
	Games: CMS for names and descriptions, visibility ecc... (only on existing games, this feature is not for creating or changing games and their behaviour)
	Users: list all active users, change roles, ban. (TODO: see if its actually feasible, otherwise just use the playfab page) 
- API middleware to apply DRY on api methods for checks early returns
- Online player counter based on last request done
	Just an idea: i need to verify if its really the best approach.
- Queue system if 20 signalR connection are already occupied
	really low priority