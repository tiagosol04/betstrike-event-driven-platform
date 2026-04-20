FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/GeradorDadosFutebol.Web/*.csproj src/GeradorDadosFutebol.Web/
COPY src/Application/*.csproj src/Application/
COPY src/Domain/*.csproj src/Domain/
COPY src/Infrastructure/*.csproj src/Infrastructure/

RUN dotnet restore src/GeradorDadosFutebol.Web/*.csproj

COPY . .

RUN dotnet publish src/GeradorDadosFutebol.Web/*.csproj -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "GeradorDadosFutebol.Web.dll"]