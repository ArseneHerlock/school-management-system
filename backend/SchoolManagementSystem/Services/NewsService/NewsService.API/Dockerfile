FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["Services/NewsService/NewsService.API/NewsService.API.csproj", "Services/NewsService/NewsService.API/"]
COPY ["Services/NewsService/NewsService.Application/NewsService.Application.csproj", "Services/NewsService/NewsService.Application/"]
COPY ["Services/NewsService/NewsService.Domain/NewsService.Domain.csproj", "Services/NewsService/NewsService.Domain/"]
COPY ["Services/NewsService/NewsService.Infrastructure/NewsService.Infrastructure.csproj", "Services/NewsService/NewsService.Infrastructure/"]

RUN dotnet restore "Services/NewsService/NewsService.API/NewsService.API.csproj"

COPY . .
WORKDIR "/src/Services/NewsService/NewsService.API"
RUN dotnet build "NewsService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
RUN dotnet publish "NewsService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
VOLUME ["/app/uploads"]
ENTRYPOINT ["dotnet", "NewsService.API.dll"]
