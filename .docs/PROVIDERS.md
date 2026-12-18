# GandoGames provider comparison

Reviewed 2026-12-18 against [REQUIREMENTS.md](REQUIREMENTS.md) and the [current architecture](ARCHITECTURE.md). This is a proposal. Production traffic and latency have not been measured.

## Decision

Use **Cloudflare Workers Free** for Angular, the TypeScript API, room coordination and storage. Use **Firebase Spark** for social sign-in and Web Push via Firebase Cloud Messaging (FCM). Keep both accounts on their free plans. Defer file storage and transactional email until needed.

The deciding factor is room ownership. Every request for the same room can reach the same logical [Durable Object](https://developers.cloudflare.com/durable-objects/concepts/what-are-durable-objects/), even when players use different browsers. Its SQLite storage survives eviction. This removes the need to route by cookie, rent a load balancer or coordinate multiple copies of a room through Azure Blob leases. Existing TypeScript game engines and shared contracts can stay. The main migration costs are replacing SignalR, moving PlayFab data and preserving account identity.

**If C# is a priority**, pilot the [hybrid home NUC](#home-nuc-hosting) first if the machine is already online and can be isolated. Choose it only after measuring spare capacity, home upload latency and additional electricity. For a strict zero-incremental-cost target, keep the managed baseline.

**Managed C# alternative:** run ASP.NET Core and SignalR in one Docker service on [Render Free](https://render.com/docs/free) without a payment method, with [Supabase Free](https://supabase.com/pricing) for PostgreSQL and social auth. Keep the Cloudflare frontend and use browser Web Push or FCM. Choose this only if a roughly one-minute wake-up is acceptable. A Render process can restart at any time and its local files disappear. Persist before acknowledging moves and use database version checks. For durable deadlines, store due times in PostgreSQL and use a scheduled dispatcher. Supabase can pause after a week of inactivity.

## Required capabilities

Each row compares a preferred implementation with a credible alternative. An alternative may cover only that row. The cost and availability conditions below apply to the complete combination.

| Requirement | Preferred free implementation | Alternative and trade-off |
| --- | --- | --- |
| Static website hosting with SPA support | [Workers Static Assets](https://developers.cloudflare.com/workers/static-assets/routing/single-page-application/) serves Angular with SPA fallback. Reserve `/api/*` and `/ws/*` for the Worker. | [Azure Static Web Apps Free](https://learn.microsoft.com/en-us/azure/static-web-apps/quotas) keeps today's host and includes 100 GB/month. A separate API origin adds routing or CORS work. |
| Custom domain and HTTPS | [Workers Custom Domains](https://developers.cloudflare.com/workers/configuration/routing/custom-domains/) manages DNS records and certificates on an active Cloudflare zone. | Keep the current Azure custom domain and HTTPS if moving DNS is undesirable. Domain renewal is separate in both cases. |
| HTTP API hosting | [Workers Free](https://developers.cloudflare.com/workers/platform/limits/) runs the TypeScript handlers behind a thin HTTP adapter. Profile token verification and serialization against the CPU limit. | [Render Free](https://render.com/docs/free) runs a conventional server with a longer idle wake-up. |
| WebSockets / SignalR | [Hibernatable WebSockets](https://developers.cloudflare.com/durable-objects/best-practices/websockets/) keep clients connected while an idle room leaves memory. Replace the Angular SignalR transport. | [Azure SignalR Free](https://azure.microsoft.com/en-us/pricing/details/signalr-service/) preserves the client protocol but caps the unit at 20 concurrent connections and 20,000 messages/day. Multiple tabs consume connections. |
| State management (statefulness) | Resolve one Durable Object by stable room ID. Load its last committed state lazily after eviction. | Render can cache multiple rooms in one process. A restart loses the cache and requires a separate store. |
| Persistent storage | [SQLite-backed Durable Objects](https://developers.cloudflare.com/durable-objects/platform/pricing/) own live rooms. [D1 Free](https://developers.cloudflare.com/d1/platform/pricing/) stores profiles, friends, single-player saves and searchable room metadata. | Supabase Free offers 500 MB PostgreSQL and relational queries across all entities, with inactivity suspension. |
| Concurrency control | Use a synchronous SQLite transaction inside the room object. Commit the action ID, state and revision together. External awaits can interleave. | PostgreSQL row locks or conditional updates serialize writes across API instances. They require a database round trip. |
| Authentication through external providers | [Firebase Auth Spark](https://firebase.google.com/pricing) supports [Google](https://firebase.google.com/docs/auth/web/google-signin) and [Facebook](https://firebase.google.com/docs/auth/web/facebook-login). [Verify ID tokens](https://firebase.google.com/docs/auth/admin/verify-id-tokens) at the Worker and map the UID to a stable player ID. | [Supabase Auth Free](https://supabase.com/pricing) includes social OAuth and 50,000 monthly active users. Useful if PostgreSQL is already needed. |
| Push notifications | [FCM for Web](https://firebase.google.com/docs/cloud-messaging/js/client) on Spark uses a service worker, permission and VAPID credentials. Send from the backend. | Direct standards-based [Web Push](https://developer.mozilla.org/en-US/docs/Web/API/Push_API) avoids FCM-specific client code but requires subscription management and payload encryption. Both depend on browser support. |
| Scheduled jobs (Cron) | [Cron Triggers](https://developers.cloudflare.com/workers/configuration/cron-triggers/) run bounded cleanup batches for inactive rooms and guests. Free allows five triggers per account. | [Supabase Cron](https://supabase.com/docs/guides/cron) can execute SQL directly when the project is active. |
| Background tasks / durable timers | [Durable Object alarms](https://developers.cloudflare.com/durable-objects/api/alarms/) survive eviction. Schedule the earliest deadline per object, persist the rest and deduplicate retries. | [Queues Free](https://developers.cloudflare.com/queues/platform/pricing/) supports asynchronous work with 10,000 operations/day and 24-hour retention. Reads, writes and deletes count separately. |
| Environment variables and secrets management | [Worker secrets](https://developers.cloudflare.com/workers/configuration/secrets/) hold FCM credentials. Use ignored local `.dev.vars` files. | Render environment variables and secret files suit a Docker API. Neither should be bundled into Angular. |
| Logging and monitoring | [Workers Logs](https://developers.cloudflare.com/workers/observability/logs/workers-logs/) plus usage dashboards for CPU, errors, requests, storage and object duration. Sample logs and exclude tokens and private hands. | Render service logs and metrics cover the Docker process. Supabase has separate database logs. |
| Local development support | [Wrangler](https://developers.cloudflare.com/workers/development-testing/) simulates Workers, D1 and objects. Use the [Firebase Auth emulator](https://firebase.google.com/docs/emulator-suite) and test real push on HTTPS. | Docker, ASP.NET Core and local PostgreSQL offer a familiar C# workflow. Neither reproduces production cold starts. |
| CI/CD integration | [Workers Builds](https://developers.cloudflare.com/workers/ci-cd/builds/limits-and-pricing/) includes 3,000 build minutes/month. Run tests before deploy and build from the repository root for `shared/`. | Keep GitHub Actions for Azure or Wrangler deployments if the repository has free runner capacity and paid usage is disabled. |
| Automatic TypeScript type generation for a non-TypeScript backend | Reuse `shared/dto/endpoints.ts` directly with the TypeScript Worker. | For C#, export OpenAPI and run [NSwag](https://github.com/RicoSuter/NSwag) or [openapi-typescript](https://openapi-ts.dev/) in CI. Generate WebSocket event types separately from a shared schema. |

## Nice to have

| Preference | Free options | Decision |
| --- | --- | --- |
| C# API | [Render Docker](https://render.com/docs/native-runtimes) can host ASP.NET Core. Azure Static Web Apps managed functions support [C# HTTP endpoints](https://learn.microsoft.com/en-us/azure/static-web-apps/apis-overview) with a separate real-time service. | Keep TypeScript unless C# outweighs room affinity and reuse of the current game code. |
| Object storage | [Supabase Free](https://supabase.com/pricing) includes 1 GB of files. For versioned public assets only, [Workers Static Assets](https://developers.cloudflare.com/workers/static-assets/billing-and-limitations/) serves files from the build. | Add Supabase only for runtime uploads. Deployment assets cannot accept user uploads. Avoid metered storage plans with automatic overages. |
| Email delivery | [Resend Free](https://resend.com/docs/knowledge-base/account-quotas-and-limits) allows 100 emails/day and 3,000/month. [Firebase Auth emails](https://firebase.google.com/docs/auth/limits) cover verification and recovery only. | Use Firebase for account mail. For application email, verify the sender domain and enable Resend only on Free with no paid overages. |

## Constraints and failure modes

| Constraint | Assessment |
| --- | --- |
| Permanently free tier | Workers Free, SQLite Durable Objects, D1 and [Firebase Spark](https://firebase.google.com/docs/projects/billing/firebase-pricing-plans) have ongoing free plans today. No trial credits are assumed. Providers can revise terms. Existing domain renewal is outside hosting costs. |
| No automatic charges when exceeding free quotas | Stay on Workers Free and Spark. Do not link a billing account to Firebase, upgrade Workers or provision metered add-ons. Exhaustion can interrupt service. A spending alert alone is insufficient. Verify plan names before deploying. |
| Acceptable cold start times | **Pending test.** Measure the first authenticated move after idle, hibernation and redeployment from Italy. Separate login time from room restore time. Render sleeps after 15 idle minutes and documents a wake-up around one minute. |
| Sufficient resource and usage quotas | **Pending measurement.** The requirements specify no peak traffic or latency targets. Compare a busy game night against the limits below before switching DNS. Include staging and other projects sharing the account. |

### Daily capacity of the preferred combination

| Meter | Free allowance | What to measure |
| --- | --- | --- |
| [Worker](https://developers.cloudflare.com/workers/platform/limits/) | 100,000 dynamic requests/day, 10 ms CPU per HTTP request | API calls and socket upgrades. Serve static files directly. Network wait and CPU time are different. |
| [Durable Object compute](https://developers.cloudflare.com/durable-objects/platform/pricing/) | 100,000 requests and 13,000 GB-s/day | Include alarms, RPC and connections. Twenty inbound WebSocket messages count as one request for pricing. Outbound messages are excluded. |
| [Room SQLite](https://developers.cloudflare.com/durable-objects/platform/pricing/) and [D1](https://developers.cloudflare.com/d1/platform/pricing/) | Each product lists 5 million rows read/day, 100,000 rows written/day and 5 GB total | Count index updates, cleanup and reconnect reads. The storage allowance is cumulative. |
| [Firebase Spark](https://firebase.google.com/pricing) | FCM is free. Social sign-in is available on Spark. | Check [authentication limits](https://firebase.google.com/docs/auth/limits) for the enabled flows. Exclude SMS and paid server functions. |

At 128 MB per active object, 13,000 GB-s is about **28.2 aggregate object-hours/day** using 0.128 GB per object. For example, eight continuously active rooms for three hours use about 11,059 GB-s. Ten for three hours use about 13,824 GB-s and exceed the allowance. These are illustrative estimates before hibernation and other objects. Avoid a continuously active global lobby or one always-on object per player. Test with actual heartbeat traffic because it can prevent hibernation.

When a write fails, leave the last committed revision intact and ask the client to resynchronize. Do not broadcast an uncommitted move. Daily object limits reset at midnight UTC. A full database requires cleanup.

### Why not consolidate on AWS or Azure?

- [AWS Amplify Basic](https://aws.amazon.com/amplify/pricing/) is a credible free SPA, PostgreSQL and auth bundle. Its [limits](https://docs.aws.amazon.com/amplify/latest/userguide/pricing.html) include 100 GB transfer and one million CDN requests per month. Backends can pause after seven inactive days. The [hosting runtime](https://docs.aws.amazon.com/amplify/hosting/userguide/ssr-deployment-specification.html) supports Node.js and provides no room affinity guarantee. An external room service would still be needed. Adding a separately metered Lambda or API Gateway would defeat the hard cost constraint.
- **Azure** is the lowest-change frontend option. Keep Static Web Apps Free during the pilot. SignalR Free's connection ceiling and the current dependency on Blob leases make a full Azure stack less attractive. Do not assume a separate storage account is covered by the static hosting plan.
- **Render + Supabase** is the strongest C# option. Render includes 750 hours/month per workspace. With no payment method, usage limits can suspend services or block builds. Test the complete wake-up path, including PostgreSQL, before committing to this combination.

## Home NUC hosting

**Best home option is hybrid.** Keep Angular on Cloudflare and run the API, SignalR and database together on the home machine. This makes C# practical without Render's inactivity timeout. It also makes every game dependent on the home connection. Keep the managed recommendation if the budget includes every extra kWh or if nobody can maintain the server.

| Decision | Managed baseline | Hybrid NUC | All application hosting at home |
| --- | --- | --- | --- |
| Angular, HTTPS and DNS | Workers Static Assets | Same frontend, separate API hostname through a named tunnel | Serve the Angular build with SPA fallback from a local reverse proxy. Route API and hub paths first. Use a tunnel for public HTTPS. |
| API and real-time | TypeScript, Durable Objects, WebSockets | One ASP.NET Core container with built-in SignalR, or keep TypeScript and use a Node server | Same as hybrid. A single origin simplifies browser configuration. |
| State and persistence | Per-room SQLite plus D1 | Lazy room cache and local PostgreSQL on a persistent volume. SQLite is the lighter single-process pilot. | Same, with optional local files on a separate backed-up volume. |
| Auth, push and mail | Firebase Spark, optional Resend | Keep Firebase or initially preserve the existing identity flow. No need for a second real-time service. | Validate external OAuth identities on the server and manage sessions locally. Send standards-based Web Push. Keep optional mail delivery external. |
| Loss of home power or internet | No impact on the hosted service | Site still loads and can display an outage message. Games and API stop. | Frontend and games both become unreachable. |
| Main reason to choose | Minimal home maintenance | Always-on C# and SignalR, static traffic stays off the uplink | Local control of all deployable components. Little cost advantage over free static hosting. |

“All at home” covers the application and its data. A tunnel still uses Cloudflare for ingress. DNS, certificate authorities, Google/Facebook sign-in and browser push delivery remain external dependencies. A direct HTTPS endpoint can remove the tunnel dependency at a higher operational cost.

### Capacity and performance

The existing Docker host reported model U500, an Intel Core i3-5005U at 2 GHz, four logical CPUs, 7.7 GiB RAM and 39 GiB free on the root filesystem. During one read-only observation, 18 containers were running, 1.3 GiB RAM was available and 2.0 GiB of swap was occupied. Confirm this is the intended NUC. Swap occupancy alone does not establish active paging. These figures describe a shared host, not a capacity guarantee.

- **Pilot on the existing machine first.** Start one API instance with SQLite on local persistent disk. Serialize mutations per room and use a transactional revision check. [SQLite serializes writes](https://www.sqlite.org/isolation.html) across rooms, so measure write contention. Try PostgreSQL if concurrent writes justify the extra process and memory. Avoid an external database round trip per move.
- **Preserve state across restarts.** Commit action IDs and revisions before notifying clients. Store scheduled deadlines in the database, resume overdue jobs on startup and deduplicate them. A hosted background service handles cleanup. Use Docker Compose locally and reuse the OpenAPI and event generation checks above for C#.
- **Measure from outside the LAN.** Replay a representative busy evening while the other containers run their usual workloads. Compare p50 and p95 move-to-broadcast time, reconnects and cold recovery with the managed pilot. Monitor available RAM, swap-in/out, CPU, disk latency, upload saturation and packet loss. Include a household upload or backup in the test. Avoid a migration if existing services slow down.
- **Budget outbound bandwidth.** Eight recipients receiving 4 KiB each twice per second use about 0.52 Mbit/s per room before protocol overhead. Ten such rooms need about 5.24 Mbit/s. These are sample payloads. Measure actual per-player messages, reconnect snapshots and concurrent downloads. A free CDN helps static files but each live update still leaves home.

### Public access and isolation

| Ingress | Requirements and risk | Verdict |
| --- | --- | --- |
| [Named Cloudflare Tunnel](https://developers.cloudflare.com/cloudflare-one/networks/connectors/cloudflare-tunnel/) | The connector opens outbound connections. No router port forwarding or public residential IP is required, including behind CGNAT. Cloudflare terminates public TLS and becomes an availability dependency. | Preferred on the [Free plan](https://developers.cloudflare.com/cloudflare-one/account-limits/). Use a stable hostname and the existing domain. |
| Direct HTTPS reverse proxy | Requires publicly reachable addressing, firewall rules, DNS updates for a changing IP and certificate renewal. Verify ISP hosting terms and CGNAT first. Exposes the residential address and uplink to abuse. | Only if removing the tunnel is essential. Allow inbound TCP 443 to an isolated proxy only, with DNS-based certificate validation. Check IPv6 separately. |
| Private VPN only | Players need authorized private connectivity. No public game endpoint. | Good for administration or a closed pilot. Adds friction for guests. |

A [published route](https://developers.cloudflare.com/cloudflare-one/networks/connectors/cloudflare-tunnel/routing-to-tunnel/) makes the application publicly reachable even with no router ports open. A compromised public container could reach other home devices unless explicitly isolated.

1. Place the service in a separate VM or restricted network segment where possible. Deny access to the rest of the LAN, router administration and unrelated containers. If the shared host cannot enforce this boundary, keep production in the cloud. Give the connector access only to the proxy or API. Keep the database on a private container network with [no published ports](https://docs.docker.com/engine/network/port-publishing/).
2. Keep SSH, Docker, monitoring and database administration behind private access with strong authentication. Follow [Docker security guidance](https://docs.docker.com/engine/security/). Run application containers without root or privileged mode, never mount the Docker socket into them, limit memory and CPU, rotate secrets and patch the host and images. Store credentials outside Git and images.
3. For hybrid hosting, allow only the production frontend origin for browser API access. [Check WebSocket origins separately](https://learn.microsoft.com/en-us/aspnet/core/signalr/security), authenticate hub connections and authorize every room operation. Redact access tokens from logs. Limit connection counts, message sizes and rates in the app. [Cloudflare inspects the upgrade](https://developers.cloudflare.com/network/websockets/) but subsequent frames bypass WAF inspection. Reconnect and reload the last committed revision after interruption.

### CI/CD and recovery

- **Build off the home network.** Use [GitHub-hosted Actions](https://docs.github.com/en/billing/concepts/product-billing/github-actions) for tests, contract generation and image builds. Publish a versioned image to [GHCR](https://docs.github.com/en/billing/concepts/product-billing/github-packages) only from protected releases. Use standard runners with paid usage blocked. Check the repository owner's billing configuration first. If paid use cannot be blocked, build locally from reviewed tags instead.
- **Pull from home.** A scheduled host service checks for an approved release, verifies its image digest against a trusted release manifest and pulls with read-only registry credentials. Keep deployment permissions separate from the app. Avoid public SSH, inbound deployment webhooks and [untrusted CI jobs on a home runner](https://docs.github.com/en/actions/reference/security/secure-use). For hybrid hosting, deploy backward-compatible API changes before the frontend.
- **Deploy safely.** Drain active rooms or schedule maintenance, back up before schema changes, start the new image and check health plus a test hub connection. Roll back to the previous digest on failure. Use backward-compatible migrations or a tested database restore plan. Expect sockets to reconnect during single-instance deployment.
- **Plan for failure.** Enable restart after power loss, rotate logs and watch disk space, container restarts and external reachability. Run daily encrypted [PostgreSQL dumps](https://www.postgresql.org/docs/current/backup-dump.html) or consistent [SQLite backups](https://sqlite.org/backup.html), keep a copy off the NUC and test restoration on another machine. Daily backups alone can lose up to a day of changes after disk failure. A UPS helps short outages only if it also powers the router and modem.

### Electricity and actual cost

Assume existing hardware, flat-rate internet and no paid services. Measure average wall power over comparable weeks with and without GandoGames. Use the difference if the NUC already runs continuously. If it would otherwise be off, count the whole machine and any extra network equipment. CPU specifications do not measure power at the socket.

**Annual electricity cost = average additional watts × 8.76 × marginal electricity price in EUR/kWh.** The example price of EUR 0.30/kWh is illustrative. Substitute the variable cost from the household bill.

| Added average power | kWh/year | EUR/month | EUR/year |
| --- | ---: | ---: | ---: |
| 2 W | 17.52 | 0.44 | 5.26 |
| 5 W | 43.80 | 1.10 | 13.14 |
| 10 W | 87.60 | 2.19 | 26.28 |
| 20 W | 175.20 | 4.38 | 52.56 |

Hardware replacement, a UPS, backup media, domain renewal, ISP upgrades and maintenance time are excluded. Both home options can avoid new hosting subscriptions. Neither guarantees zero incremental household cost. If the pilot needs more RAM, paid storage or a different broadband plan, revisit the managed option before buying hardware.

## Pilot before migrating

1. Deploy one isolated Poker room with test users. Preserve the HTTP snapshot and per-player view described in [ARCHITECTURE.md](ARCHITECTURE.md). Use a room socket for game events and a separate user channel for invitations outside rooms. Include both in usage tests.
2. Submit simultaneous moves, duplicate one request and reconnect after eviction. Require exactly one committed revision per accepted action, no lost acknowledged moves and no exposure of other hands. Persist a pending event in the same [local transaction](https://developers.cloudflare.com/durable-objects/api/sqlite-storage-api/) if an update must reach D1. Retry by event ID. The two stores have no shared transaction.
3. Test guest, Google and Facebook login, then verify the mapping from PlayFab IDs to new identities before importing profiles. Test push with the page closed on supported devices. Keep the current login path until account continuity is verified.
4. Record cold and warm p95 latency, CPU, active object duration and storage operations. Repeat with idle sockets and a busy lobby. Set acceptance thresholds from actual usage and compare with the current site. Keep production on the current stack if the pilot misses a required limit.
