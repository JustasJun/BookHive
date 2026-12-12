
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./
COPY BookHive.Shared/BookHive.Shared.csproj BookHive.Shared/
COPY BookHive.Frontend/BookHive.Frontend.csproj BookHive.Frontend/

RUN dotnet restore BookHive.Frontend/BookHive.Frontend.csproj

COPY BookHive.Shared/ BookHive.Shared/
COPY BookHive.Frontend/ BookHive.Frontend/

RUN dotnet publish BookHive.Frontend/BookHive.Frontend.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet BookHive.Frontend.dll"]
