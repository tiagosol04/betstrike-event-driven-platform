# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar ficheiros de projeto primeiro para aproveitar cache
COPY gestor-apostas/gestor-apostas.csproj gestor-apostas/
COPY GestorApostas.Application/GestorApostas.Application.csproj GestorApostas.Application/
COPY GestorApostas.Domain/GestorApostas.Domain.csproj GestorApostas.Domain/
COPY GestorApostas.Infrastructure/GestorApostas.Infrastructure.csproj GestorApostas.Infrastructure/

# Restore
RUN dotnet restore gestor-apostas/gestor-apostas.csproj

# Copiar o resto do código
COPY . .

# Publish
RUN dotnet publish gestor-apostas/gestor-apostas.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "gestor-apostas.dll"]