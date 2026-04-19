FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/PlataformaResultados.PresentationApi/PlataformaResultados.Presentation.csproj", "src/PlataformaResultados.PresentationApi/"]
COPY ["src/PlataformaResultados.Application/PlataformaResultados.Application.csproj", "src/PlataformaResultados.Application/"]
COPY ["src/PlataformaResultados.Domain/PlataformaResultados.Domain.csproj", "src/PlataformaResultados.Domain/"]
COPY ["src/PlataformaResultados.Infrastructure/PlataformaResultados.Infrastructure.csproj", "src/PlataformaResultados.Infrastructure/"]

RUN dotnet restore "src/PlataformaResultados.PresentationApi/PlataformaResultados.Presentation.csproj"

COPY . .

WORKDIR "/src/src/PlataformaResultados.PresentationApi"
RUN dotnet publish "PlataformaResultados.Presentation.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PlataformaResultados.Presentation.dll"]