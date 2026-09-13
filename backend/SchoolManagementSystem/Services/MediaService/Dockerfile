FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["MediaService.API/MediaService.API.csproj", "MediaService.API/"]
COPY ["MediaService.Application/MediaService.Application.csproj", "MediaService.Application/"]
COPY ["MediaService.Domain/MediaService.Domain.csproj", "MediaService.Domain/"]
COPY ["MediaService.Infrastructure/MediaService.Infrastructure.csproj", "MediaService.Infrastructure/"]
RUN dotnet restore "MediaService.API/MediaService.API.csproj"
COPY . .
WORKDIR "/src/MediaService.API"
RUN dotnet build "MediaService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MediaService.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Tạo sẵn thư mục uploads để tránh lỗi DirectoryNotFound khi run container
RUN mkdir -p uploads

ENTRYPOINT ["dotnet", "MediaService.API.dll"]
