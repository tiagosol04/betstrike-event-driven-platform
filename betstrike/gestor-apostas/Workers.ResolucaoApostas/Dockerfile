FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Workers.ResolucaoApostas/Workers.ResolucaoApostas.csproj", "Workers.ResolucaoApostas/"]
COPY ["GestorApostas.Application/GestorApostas.Application.csproj", "GestorApostas.Application/"]
COPY ["GestorApostas.Infrastructure/GestorApostas.Infrastructure.csproj", "GestorApostas.Infrastructure/"]
COPY ["GestorApostas.Domain/GestorApostas.Domain.csproj", "GestorApostas.Domain/"]

RUN dotnet restore "Workers.ResolucaoApostas/Workers.ResolucaoApostas.csproj"

COPY . .

WORKDIR "/src/Workers.ResolucaoApostas"
RUN dotnet publish "Workers.ResolucaoApostas.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Workers.ResolucaoApostas.dll"]