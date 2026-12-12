
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./

COPY BookHive.Shared/BookHive.Shared.csproj BookHive.Shared/
COPY BookHive.Backend/BookHive.Backend.csproj BookHive.Backend/

RUN dotnet restore BookHive.Backend/BookHive.Backend.csproj

COPY BookHive.Shared/ BookHive.Shared/
COPY BookHive.Backend/ BookHive.Backend/

RUN dotnet publish BookHive.Backend/BookHive.Backend.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet BookHive.Backend.dll"]
