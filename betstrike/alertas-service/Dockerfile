FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["alertas-service/*.csproj", "alertas-service/"]

RUN dotnet restore "alertas-service/BetStrike.Alertas.Service.csproj"

COPY . .

WORKDIR "/src/alertas-service"
RUN dotnet publish "BetStrike.Alertas.Service.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "BetStrike.Alertas.Service.dll"]