FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Apostadores.Simulator/*.csproj", "Apostadores.Simulator/"]

RUN dotnet restore "Apostadores.Simulator/Apostadores.Simulator.csproj"

COPY . .

WORKDIR "/src/Apostadores.Simulator"
RUN dotnet publish "Apostadores.Simulator.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Apostadores.Simulator.dll"]