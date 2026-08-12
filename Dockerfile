# Two images, one build. The API and the worker share every layer up to
# `publish`, so building both costs barely more than building one and the two
# can never drift apart in dependency versions.
#
#   docker build --target api    -t stocash:latest        .
#   docker build --target worker -t stocash-worker:latest .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore against the project graph only, so a source-only change does not
# invalidate the restore layer.
COPY Directory.Build.props ./
COPY src/StoCash.Domain/StoCash.Domain.csproj src/StoCash.Domain/
COPY src/StoCash.Infrastructure/StoCash.Infrastructure.csproj src/StoCash.Infrastructure/
COPY src/StoCash.Application/StoCash.Application.csproj src/StoCash.Application/
COPY src/StoCash.Email/StoCash.Email.csproj src/StoCash.Email/
COPY src/StoCash.Api/StoCash.Api.csproj src/StoCash.Api/
COPY src/StoCash/StoCash.csproj src/StoCash/
COPY src/StoCash.Worker/StoCash.Worker.csproj src/StoCash.Worker/
RUN dotnet restore src/StoCash/StoCash.csproj \
	&& dotnet restore src/StoCash.Worker/StoCash.Worker.csproj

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

RUN mkdir -p /data && chown app:app /data

COPY --from=build /app/worker .

ENV ConnectionStrings__Default="Data Source=/data/stocash.db"

# Every run is short-lived, so tiering never pays for itself here: the JIT
# would still be warming up when the process exits.
ENV DOTNET_TieredPMStubs=0
ENV DOTNET_TC_QuickJitForLoops=1

VOLUME /data

USER app
ENTRYPOINT ["dotnet", "StoCash.Worker.dll"]
