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
RUN dotnet restore src/StoCash/StoCash.csproj

COPY .editorconfig ./
COPY src/ src/
RUN dotnet publish src/StoCash/StoCash.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN mkdir -p /data && chown app:app /data

COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__Default="Data Source=/data/stocash.db"

VOLUME /data
EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "StoCash.dll"]
