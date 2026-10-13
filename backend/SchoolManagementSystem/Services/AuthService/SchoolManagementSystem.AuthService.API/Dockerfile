FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore "Services/AuthService/SchoolManagementSystem.AuthService.API/SchoolManagementSystem.AuthService.API.csproj"
RUN dotnet publish "Services/AuthService/SchoolManagementSystem.AuthService.API/SchoolManagementSystem.AuthService.API.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=
ENV Kestrel__Endpoints__Http__Url=http://+:8080
ENV Kestrel__Endpoints__Grpc__Url=http://+:8081
EXPOSE 8080 8081
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SchoolManagementSystem.AuthService.API.dll"]
