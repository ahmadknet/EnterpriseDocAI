FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/IngestionWorker/IngestionWorker.csproj", "src/IngestionWorker/"]
COPY ["src/Shared/Shared.csproj", "src/Shared/"]
RUN dotnet restore "src/IngestionWorker/IngestionWorker.csproj"
COPY . .
WORKDIR "/src/src/IngestionWorker"
RUN dotnet publish "IngestionWorker.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "IngestionWorker.dll"]
