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

The API owns the schema. It runs `Migrate()` and sets `journal_mode=WAL` at
startup — the worker never migrates, so a scheduled run can never race a
deployment.

> **Start the API at least once before enabling the timer.** Until it has, the
> database does not exist and worker runs will fail (visibly, in `journalctl`).

## 3. Put a proxy in front

Both containers bind to `127.0.0.1` and neither is reachable from the internet.
One proxy terminates TLS and forwards to the web service:

```bash
cp deploy/Caddyfile.example /etc/caddy/Caddyfile
# replace stocash.example with the real domain
systemctl reload caddy
```

Caddy is suggested because it obtains and renews the certificate itself, which
on a small VPS removes a certbot timer, a renewal hook and a class of expiry
incident. Anything else works — the only requirement is that it forwards to
`127.0.0.1:3000`.

**The API is deliberately not proxied.** The browser never calls it: the web
service holds the session token server-side and makes every API call itself.
Publishing the API would add a second entry point for no gain, and is what
would force CORS configuration that is currently unnecessary.

For external sign-in, the API and the web service must agree on the public
origin:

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

This installs both units, writes the interval into a drop-in, creates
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
