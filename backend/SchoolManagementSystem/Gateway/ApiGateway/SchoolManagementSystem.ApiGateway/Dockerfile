FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore "Gateway/ApiGateway/SchoolManagementSystem.ApiGateway/SchoolManagementSystem.ApiGateway.csproj"
RUN dotnet publish "Gateway/ApiGateway/SchoolManagementSystem.ApiGateway/SchoolManagementSystem.ApiGateway.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8081
ENV ASPNETCORE_HTTP_PORTS=
ENV ASPNETCORE_URLS=http://+:8081
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SchoolManagementSystem.ApiGateway.dll"]
