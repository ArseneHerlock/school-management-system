FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Services/ParentService/ParentService.API/ParentService.API.csproj", "Services/ParentService/ParentService.API/"]
COPY ["Services/ParentService/ParentService.Application/ParentService.Application.csproj", "Services/ParentService/ParentService.Application/"]
COPY ["Services/ParentService/ParentService.Domain/ParentService.Domain.csproj", "Services/ParentService/ParentService.Domain/"]
COPY ["Services/ParentService/ParentService.Infrastructure/ParentService.Infrastructure.csproj", "Services/ParentService/ParentService.Infrastructure/"]
COPY ["Shared/Contracts/SchoolManagementSystem.Contracts/SchoolManagementSystem.Contracts.csproj", "Shared/Contracts/SchoolManagementSystem.Contracts/"]
RUN dotnet restore "Services/ParentService/ParentService.API/ParentService.API.csproj"
COPY . .
WORKDIR "/src/Services/ParentService/ParentService.API"
RUN dotnet build "ParentService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ParentService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ParentService.API.dll"]
