# Deploying sto.cash on a Linux VPS

Two pieces, deliberately shaped differently:

| Component | Lifetime | Started by |
|---|---|---|
| `stocash` (API) | resident | Docker (`docker compose up -d`) |
| `stocash-worker` | one run, then exits | systemd timer → `docker run --rm` |

```
Linux VPS
│
├── Docker
│   └── stocash-api            resident, serves HTTP
│
└── systemd timer              every 5 min (configurable)
        │
        ▼
    stocash-worker.service     Type=oneshot
        │
        ▼
    docker run --rm            container created on demand
        │
        ▼
    StoCash.Worker             one ingestion pass
        │
        └── exit 0 / non-zero  container removed
```

Nothing .NET stays resident to wait for the next run. Between ticks the worker
costs exactly zero RAM and zero CPU: there is no process, and no container.

## Why this shape

The polling used to live inside the API as a `BackgroundService` with a
`PeriodicTimer`. That kept a thread, a timer and a persistent authenticated
IMAP connection alive inside the API process for the entire life of the
container, purely to wake up every minute.

Now `EmailIngestionRunner` is an ordinary class with one method,
`RunOnceAsync`. It has no idea what triggered it. The worker calls it once and
exits; a future Gmail → Pub/Sub → HTTP endpoint would call
`EmailIngestionPipeline.ProcessAsync` with the pushed message instead. Moving
from polling to event-driven does not require touching the processing code —
only what calls it.

## Prerequisites

Any modern Linux distribution with **Docker** and **systemd**. The units use no
distribution-specific paths. Two things do vary and are worth checking:

- **Docker's path.** The units hardcode `/usr/bin/docker` (Debian/Ubuntu,
  Fedora, Arch). On distributions where it is `/usr/local/bin/docker`, adjust
  `ExecStart` or symlink it.
- **SELinux** (Fedora/RHEL/CentOS). If enforcing, a bind mount would need
  `:z`. The units use a *named volume*, which is not affected.

The repository does not pin a distribution; nothing else here depends on one.

## 1. Build the images

Both come from the same `Dockerfile` via build targets, so they can never
drift apart in dependency versions:

```bash
docker build --target api    -t stocash:latest        .
docker build --target worker -t stocash-worker:latest .
```

The worker uses the `runtime` base image, not `aspnet`: it serves no HTTP, and
the image is pulled and started on every tick.

## 2. Start the API and the web service

```bash
cp .env.example .env      # fill in real values; .env is gitignored
docker compose up -d --build
```

The compose file sets `Deployment__Mode=Cloud`. `appsettings.json` defaults to
`SelfHosted`, which is right only when the operator reads their own mailbox:
it skips attribution by ingest address and the forwarding self-test, so a
service hosting several customers must never run in it.

The API owns the schema. It runs `Migrate()` and sets `journal_mode=WAL` at
startup — the worker never migrates, so a scheduled run can never race a
deployment.

> **Start the API at least once before enabling the timer.** Until it has, the
> database does not exist and worker runs will fail (visibly, in `journalctl`).

## 3. Put a proxy in front

Both containers bind to `127.0.0.1` and neither is reachable from the internet
directly. One Caddy terminates TLS for two names:

| Name | Forwards to | Who calls it |
|---|---|---|
| `stocash.example` | web, `127.0.0.1:3000` | browsers: the console and the payment pages |
| `api.stocash.example` | API, `127.0.0.1:8080` | the mobile app, the Cloudflare email relay, API-key integrations, uptime monitors |

```bash
cp deploy/Caddyfile.example /etc/caddy/Caddyfile
# replace stocash.example with the real domain, in both blocks
systemctl reload caddy
```

Caddy is suggested because it obtains and renews the certificates itself,
which on a small VPS removes a certbot timer, a renewal hook and a class of
expiry incident. Anything else works if it forwards the two names to those two
ports and sets `X-Forwarded-For` to the client address.

The browser still never calls the API: the web service holds the session token
server-side and makes every API call itself, so the API needs no CORS.

**Who the visitor is.** Every request reaches the API through a proxy — Caddy,
and for browsers the web service as well — so the API's own peer address is
always a proxy's. The rate limits (payment lookup, profile code, sign-in and
sign-up) would then be one bucket shared by every visitor. The compose file
pins the network to `172.30.0.0/24` and sets `Proxy__TrustedNetworks__0` to
it: requests from there may name the visitor in `X-Forwarded-For`, and the web
service forwards the address Caddy gave it. Nobody else is believed. If
Cloudflare's proxy sits in front of Caddy, add Cloudflare's ranges as
`trusted_proxies` in Caddy, or every visitor will be Cloudflare.

The limits are per visitor per minute (an IPv6 visitor is its /64) and can be
tuned without a rebuild: `RateLimits__PublicPaymentPerMinute` (30),
`RateLimits__ProfileUnlockPerMinute` (10), `RateLimits__CodeCheckoutPerMinute`
(10, a payment code link creating a payment), `RateLimits__AuthPerMinute` (10),
`RateLimits__OAuthPerMinute` (20, Google/GitHub sign-in and the Gmail
callback), `RateLimits__MailboxProbePerMinute` (5). The relay route is limited
in how many messages it buffers at once instead, `RateLimits__InboundConcurrency`
(8, the rest queue).

The mobile app is built against the API's public origin
(`StoCash.ApiBaseUrl` → `https://api.stocash.example`), and the Cloudflare
Worker posts to `https://api.stocash.example/inbound/email`
(see `deploy/cloudflare/README.md`).

For external sign-in, the API and the web service must agree on the public
origin of the console:

```
OAuth__RedirectBaseUrl=https://stocash.example    # on the api service
PUBLIC_URL=https://stocash.example                # on the web service
```

The provider redirects the browser to the web service, which forwards the code
to the API. Both sides rebuild the same redirect URI; a mismatch is refused by
the provider.

## 4. Install the timer

```bash
sudo ./deploy/install-worker.sh                      # every 5 minutes
sudo STOCASH_WORKER_INTERVAL=15min ./deploy/install-worker.sh
```

This installs the units for all four jobs (ingestion, collection, bank sync,
backup),
writes the ingestion interval into a drop-in, creates
`/etc/stocash/worker.env` (0600) from the template, and enables the timer.

Then fill in the secrets:

```bash
sudo -e /etc/stocash/worker.env
```

### Changing the interval later

No rebuild, no reinstall:

```bash
sudo systemctl edit stocash-worker.timer
#   [Timer]
#   OnUnitActiveSec=2min
sudo systemctl restart stocash-worker.timer
```

systemd cannot read `OnUnitActiveSec` from an environment variable at runtime,
which is why the interval lives in a drop-in rather than in `worker.env`. The
install script writes that drop-in for you from `STOCASH_WORKER_INTERVAL`.

## 5. Verify

```bash
systemctl list-timers stocash-worker.timer     # next and last run
systemctl status stocash-worker.timer          # timer state
systemctl status stocash-worker.service        # last run's result and exit code
journalctl -u stocash-worker.service -f        # follow
journalctl -u stocash-worker.service -p err    # errors only
journalctl -u stocash-worker.service --since "1 hour ago"
```

Confirm nothing is left behind between runs — this should print nothing:

```bash
docker ps -a --filter name=stocash-worker
```

## 6. Run it manually

Through systemd (identical to what the timer does, and logged the same way):

```bash
sudo systemctl start stocash-worker.service
journalctl -u stocash-worker.service -n 50
```

Or directly, to see the exit code:

```bash
docker run --rm --name stocash-worker \
    --env-file /etc/stocash/worker.env \
    -v stocash-data:/data \
    stocash-worker:latest
echo "exit=$?"
```

## Health

`GET /health` answers `200 {"status":"ok"}` when the process is up and the
database opens, and `503` otherwise. It says nothing else. The compose
healthcheck uses it, so `docker ps` shows `healthy`. Point an external uptime
monitor at `https://api.stocash.example/health` — it is the one signal that
covers TLS, Caddy, the container and the database at once.

## Plans (Cloud)

Pro is paid by a yearly bank transfer; sto.cash charges nobody by itself.
Publish a payment code for it from your own sto.cash account (for example
`sto.cash/<your slug>/pro`, 49 € a year) and set its link as
`Plans__UpgradeUrl` in the API's environment, so Settings › Plan sends Free
accounts there. When the transfer arrives, record it:

```bash
docker run --rm --env-file /etc/stocash/worker.env -v stocash-data:/data \
    stocash-worker:latest plan customer@example.com 2027-12-31   # Pro through that day (UTC)
docker run --rm --env-file /etc/stocash/worker.env -v stocash-data:/data \
    stocash-worker:latest plan customer@example.com free         # back to Free now
```

An unknown address exits with code 5. Nothing renews or expires by a job:
an account whose date has passed is simply on Free again, and keeps what it
already has. Self-hosted deployments have no plans and no limits.

## Backups

`stocash-backup.timer` runs `stocash-worker backup` every night at 03:15. The
job copies the database with SQLite's `VACUUM INTO` — a consistent snapshot,
safe while the API is writing in WAL mode — into the `stocash-backups` volume
as `stocash-<UTC timestamp>.db`, and keeps the newest 14 (`Backup__Keep` in
`worker.env`). A failed copy fails the unit.

```bash
sudo systemctl start stocash-backup.service          # copy now
journalctl -u stocash-backup.service -n 20
docker run --rm -v stocash-backups:/b --entrypoint ls stocash-worker:latest -l /b
```

**A volume on the same disk is not a backup of the disk.** It protects against
a bad migration, a mistaken delete or a corrupted file, not against losing the
VPS. Copy the directory off the machine as well — for example with restic or
rclone from the host, reading `/var/lib/docker/volumes/stocash-backups/_data`,
on a timer after 03:15. The files are self-contained SQLite databases; nothing
else is needed to restore one.

**Restore** (the API must be stopped, or it will keep writing the old file):

```bash
docker compose stop api
docker run --rm -v stocash-data:/data -v stocash-backups:/b \
    --entrypoint sh stocash-worker:latest \
    -c 'rm -f /data/stocash.db-wal /data/stocash.db-shm && cp /b/stocash-20261028T031500Z.db /data/stocash.db'
docker compose start api
```

Removing the `-wal` and `-shm` files matters: left in place, SQLite would try
to replay the old database's log onto the restored one. On start the API
applies any migration newer than the backup.

## Checking a change locally

There is no hosted CI. `scripts/check.sh` runs what a pull request has to
pass — locked restore, every test project, the Domain AOT analyzers, the EF
model check, CSharpier, and the web's unit tests, lint, types and formatting.
`scripts/check.sh --full` also runs the web e2e baseline and builds both
Docker images.

## Exit codes

`systemctl status` shows these; they are a stable contract
(`WorkerExitCodeMapperTests` pins them).

| Code | Meaning | What to do |
|---|---|---|
| 0 | Ran, or ingestion is disabled | nothing |
| 1 | The job threw — the exception is in the log | read `journalctl -p err` |
| 2 | Mailbox did not answer within `CycleTimeout` | check IMAP reachability |
| 3 | Cancelled (SIGTERM / `docker stop`) | expected during shutdown |
| 4 | Could not start — config or database | check `worker.env` |
| 5 | A command could not use its arguments (`plan` with an unknown address or date) | check the command line |

Every non-zero code marks the unit failed, so `systemctl status` and
`systemctl --failed` surface it without extra monitoring.

## Concurrency

Two runs must never overlap: both would read the same mailbox checkpoint and
fetch the same UID range, processing every message twice.

Three guards, cheapest first:

1. **systemd will not run a unit twice.** A unit has one active state; if
   `stocash-worker.service` is still running when the timer fires, systemd does
   not start a second instance. This alone covers the timer case, which is the
   only one that happens on a schedule.
2. **`docker run --name stocash-worker`.** A second container with that name
   fails immediately. This covers what systemd cannot see: someone running the
   container by hand while a scheduled run is in flight.
3. **`OnUnitActiveSec`** measures from when the previous run *finished*, not
   when it started, so a slow run pushes the next one back rather than stacking
   on top of it.

No application-level lock, no Redis, no advisory lock table. The two mechanisms
above are already authoritative, and a lock in the database would add a failure
mode (a stale lock after a hard kill) that neither of them has.

## Failure behaviour

- **A run fails.** The unit is marked failed and the exception is in the
  journal. The mailbox checkpoint only advances *after* a message has been
  handled, so nothing was half-consumed: the next tick reprocesses exactly what
  this run did not. Reconciliation is idempotent, so even a message processed
  twice cannot pay a payment twice.
- **No retry inside the process, by design.** The timer *is* the retry. An
  in-process retry loop would widen the window in which two attempts overlap —
  the one thing this design is careful to avoid.
- **Docker cannot start the container** (daemon down, image missing).
  `ExecStart` fails, the unit is marked failed, the reason is in the journal.
  Nothing is left running.
- **A run hangs.** The application's own `CycleTimeout` (default 2 min) fires
  first and exits 2 with a precise message. `TimeoutStartSec=300` in the unit is
  the backstop if the process is wedged below that level: systemd stops the
  unit as described under [Stopping](#stopping). The `collect` job has no
  timeout of its own, so for it this is the only bound.
- **The VPS reboots.** `OnBootSec=2min` runs once after boot, and
  `Persistent=true` means a machine that was off does not replay every missed
  tick — it runs once and returns to the normal cadence.

## Stopping

- **The API** gets 45 s (`stop_grace_period` in `docker-compose.yml`) after
  SIGTERM. ASP.NET Core stops accepting connections and lets requests already
  in flight — an inbound email being stored, say — finish, for up to its own
  30 s `ShutdownTimeout`; the extra 15 s is margin, and Docker's default of 10 s
  would have cut those requests off. If `ShutdownTimeout` is ever set
  explicitly, move `stop_grace_period` with it.
- **The API, while it is still starting.** Migrations run before the server
  listens, and ASP.NET Core's own shutdown handling is not up yet, so the API
  registers its own SIGTERM/SIGINT handler for that stretch. A stop ends the
  migration between statements, logs `Stopped while starting up`, and exits
  143. Each migration is transactional: the database stays at the last one
  fully applied and the next start carries on from there. One long statement
  cannot be interrupted, so a stop can wait for it; a second signal is not
  swallowed and ends the process outright. Without the handler the process
  would have died mid-migration with nothing logged.
- **The worker and the collection job.** systemd sends SIGTERM to the
  `docker run` client, which proxies it into the container. The worker cancels
  the run, leaves the mailbox checkpoint where it was, and exits 3 within
  seconds (a courtesy IMAP goodbye is capped at 5 s). If it does not,
  `TimeoutStopSec=30` kills the client — and since the container is not in the
  unit's cgroup, `ExecStopPost` then runs `docker rm -f` so nothing is left
  running, holding the name or writing to the database, until the next tick
  would have cleared it. `--stop-timeout` and `ExecStop=docker stop` are
  deliberately not used: they apply when something calls `docker stop`, which
  these units never do.

After changing a unit, re-run `sudo ./deploy/install-worker.sh` (it reloads
systemd), or copy the file and run `sudo systemctl daemon-reload`.

## Secrets

Secrets live in `/etc/stocash/worker.env`, root-owned and `0600`. They are
**not** in the image, the repository, the `.service` file, or the compose file.
systemd passes the path to `docker run --env-file`, so the values never appear
in the unit definition, in `systemctl cat`, or in `docker inspect`'s command
line.

`.env` (for the API, via compose) is gitignored and serves the same role.
Configuration precedence is unchanged from the rest of the project:
environment variables use `__` as the section separator
(`Email__Imap__Password` → `Email:Imap:Password`).

Rotate a credential without rebuilding anything:

```bash
sudo -e /etc/stocash/worker.env    # the next run picks it up
```

## Resource footprint

| | Before | After |
|---|---|---|
| Resident .NET processes | 1 (API, with the poller inside) | 1 (API only) |
| Resident IMAP connection | yes, permanently | only while a run is in flight |
| Idle CPU between runs | timer wakeups every minute | none |
| RAM between runs | the poller's share of the API process | none |
| Containers between runs | — | none |

`AccuracySec=30s` lets systemd batch the wakeup with others rather than waking
the CPU on its own schedule, which is the main idle-power win on a small VPS.
`RandomizedDelaySec=30s` stops several timers firing in lockstep.
