FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["AttendanceService.API/AttendanceService.API.csproj", "AttendanceService.API/"]
COPY ["AttendanceService.Application/AttendanceService.Application.csproj", "AttendanceService.Application/"]
COPY ["AttendanceService.Domain/AttendanceService.Domain.csproj", "AttendanceService.Domain/"]
COPY ["AttendanceService.Infrastructure/AttendanceService.Infrastructure.csproj", "AttendanceService.Infrastructure/"]
RUN dotnet restore "AttendanceService.API/AttendanceService.API.csproj"

COPY . .
WORKDIR "/src/AttendanceService.API"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AttendanceService.API.dll"]
