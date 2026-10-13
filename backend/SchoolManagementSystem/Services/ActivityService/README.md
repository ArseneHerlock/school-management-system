# ActivityService


# Preschool Microservices (.NET 10)

Each service is independently deployable and owns its own PostgreSQL database.

## Architecture
- ASP.NET Core REST API for gateway-facing requests.
- gRPC server for internal service-to-service calls.
- EF Core + PostgreSQL.
- RabbitMQ event publishing and a hosted consumer.
- Domain / Application / Infrastructure / API project separation.
- Dockerfile and service-specific `appsettings.json`.

## Run with Docker Compose
From the extracted service folder:
```bash
docker compose up --build
```
REST API runs on port 8080 (HTTP/1.1); internal gRPC runs on port 8081 (HTTP/2). RabbitMQ management UI:
`http://localhost:15672` (`guest` / `guest` for local development only).

## Configuration
Set these environment variables in production:
- `ConnectionStrings__Database`
- `RabbitMQ__Host`
- `RabbitMQ__Port`
- `RabbitMQ__UserName`
- `RabbitMQ__Password`
- `Grpc__DevelopmentServiceUrl` (ActivityService only)

Do not expose internal gRPC endpoints directly to the public internet. Route frontend requests through the API Gateway. Configure JWT authentication/authorization at the gateway/service boundary according to the host system's shared authentication conventions before production deployment.

## Notes
- `ChildId`, `ClassId`, `TeacherId`, and cross-service criterion IDs are identifiers owned by other services; no cross-database SQL foreign keys are created.
- Assessment result is boolean: `true = Achieved`, `false = NotAchieved`. An unassessed criterion has no assessment row.
- RabbitMQ uses durable topic exchanges and persistent messages. The included consumer logs received events; extend its handler when downstream reactions are defined.

## REST endpoints
- `GET /api/activities?page=1&pageSize=20&search=...&includeInactive=false`
- `GET /api/activities/{id}`
- `POST /api/activities`
- `PUT /api/activities/{id}`
- `DELETE /api/activities/{id}`
- `PATCH /api/activities/{id}/active` with JSON boolean body
- `PUT /api/activities/{id}/criteria` to link a criterion
- `DELETE /api/activities/{id}/criteria/{criterionId}` to unlink it

Activity creation publishes an event contract can be added at the API/application boundary; the RabbitMQ publisher is registered for service use. Cross-service criterion existence should be validated through DevelopmentService gRPC when its URL is configured.

## Database initialization
The API calls `EnsureCreatedAsync()` at startup so a fresh local database works immediately. For production, replace this with reviewed EF Core migrations managed by the deployment pipeline.
