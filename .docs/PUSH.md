# Web Push

The queue and delivery worker are currently disabled. The profile stores invitation and turn preferences with the player's subscriptions in the PlayFab server-only notifications key. Both categories default to on, but no browser receives messages until its owner opts in. Opt-in is per device. Logout revokes the subscription. SignalR remains independent.

## Local development

Start Azurite with Blob and Queue enabled. Configure AzureWebJobsStorage (UseDevelopmentStorage=true), VAPID_PUBLIC_KEY, VAPID_PRIVATE_KEY and VAPID_SUBJECT in the local Azure Functions settings alongside PlayFab and SignalR. Keep secret values outside Git.

Run `npm start` in api and site. Open http://localhost:1212/profile and opt in on this device. The development worker handles push without caching app assets or navigations, so reloads use the current build. Use HTTPS when testing from another device.

Use two test accounts that are already friends on separate browsers. Invite the second account to a waiting public or link room. Opening the notification takes the recipient to the lobby. Join and start a round. A turn is queued with five seconds of initial invisibility. A move before delivery invalidates that turn. Background the recipient browser to test OS notifications.

## Deployment

Use separate VAPID pairs per environment. Generate them in a private environment using web-push.generateVAPIDKeys(). Configure VAPID_PUBLIC_KEY, VAPID_PRIVATE_KEY and VAPID_SUBJECT (contact URL or mailto URI) in Azure Functions only. Set AzureWebJobsStorage to storage supporting Blob leases and Queues. Deploy API and site together over HTTPS. Set vapidPublicKey in the matching Angular environment to the same public key. Login and auth/check return player.notifications. PATCH /profile updates those preferences alongside the other profile fields. Only subscriptions use dedicated endpoints. Avoid rotating keys unless clients can subscribe again.

When enabled, the push-notifications queue uses base64 JSON. The worker rechecks membership, friendship for invitations, expiry and turn identity. A notification expires after two minutes for turns or five minutes for invitations. Queue delivery is at least once. Retries may reach a device again and use the same notification tag per room. Monitor push-notifications-poison and enqueue errors. An enqueue failure does not roll back a saved move.
