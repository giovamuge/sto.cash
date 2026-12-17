# Two images, one build. The API and the worker share every layer up to
# `publish`, so building both costs barely more than building one and the two
# can never drift apart in dependency versions.
#
#   docker build --target api    -t stocash:latest        .
#   docker build --target worker -t stocash-worker:latest .

# Pinned to the same SDK as global.json: a floating tag would let the image
# resolve different analyzer and ILLink packages than the committed lock files.
FROM mcr.microsoft.com/dotnet/sdk:10.0.403 AS build
WORKDIR /src

# Restore against the project graph and its lock files only, so a source-only
# change does not invalidate the restore layer. Locked mode fails the build on
# any drift from the committed packages.lock.json instead of rewriting it.
COPY global.json Directory.Build.props ./
COPY src/StoCash.Domain/*.csproj src/StoCash.Domain/packages.lock.json src/StoCash.Domain/
COPY src/StoCash.Infrastructure/*.csproj src/StoCash.Infrastructure/packages.lock.json src/StoCash.Infrastructure/
COPY src/StoCash.Application/*.csproj src/StoCash.Application/packages.lock.json src/StoCash.Application/
COPY src/StoCash.Email/*.csproj src/StoCash.Email/packages.lock.json src/StoCash.Email/
COPY src/StoCash.Identity/*.csproj src/StoCash.Identity/packages.lock.json src/StoCash.Identity/
COPY src/StoCash.Banking/*.csproj src/StoCash.Banking/packages.lock.json src/StoCash.Banking/
COPY src/StoCash.Api/*.csproj src/StoCash.Api/packages.lock.json src/StoCash.Api/
COPY src/StoCash/*.csproj src/StoCash/packages.lock.json src/StoCash/
COPY src/StoCash.Worker/*.csproj src/StoCash.Worker/packages.lock.json src/StoCash.Worker/
RUN dotnet restore src/StoCash/StoCash.csproj --locked-mode \
	&& dotnet restore src/StoCash.Worker/StoCash.Worker.csproj --locked-mode

COPY .editorconfig ./
COPY src/ src/

RUN dotnet publish src/StoCash/StoCash.csproj -c Release -o /app/api --no-restore
RUN dotnet publish src/StoCash.Worker/StoCash.Worker.csproj -c Release -o /app/worker --no-restore


# ---------------------------------------------------------------------------
# API: the resident service.
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app

RUN mkdir -p /data && chown app:app /data

COPY --from=build /app/api .

ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__Default="Data Source=/data/stocash.db"

VOLUME /data
EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "StoCash.dll"]


# ---------------------------------------------------------------------------
# Worker: started by a systemd timer, runs one ingestion pass, exits.
#
# Uses the `runtime` image rather than `aspnet`: the worker serves no HTTP, so
# the ASP.NET Core shared framework would be dead weight in an image that is
# pulled and started on every tick.
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS worker
WORKDIR /app

# /backups exists in the image, owned by the app user, so a fresh named volume
# mounted there inherits that owner; otherwise it is root's and the backup job
# cannot write to it.
RUN mkdir -p /data /backups && chown app:app /data /backups

COPY --from=build /app/worker .

ENV ConnectionStrings__Default="Data Source=/data/stocash.db"

# Every run is short-lived, so tiering never pays for itself here: the JIT
# would still be warming up when the process exits.
ENV DOTNET_TieredPMStubs=0
ENV DOTNET_TC_QuickJitForLoops=1

VOLUME /data /backups

USER app
ENTRYPOINT ["dotnet", "StoCash.Worker.dll"]
