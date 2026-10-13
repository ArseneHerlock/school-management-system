# DevelopmentService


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
Domains:
- `GET /api/domains`, `GET /api/domains/{id}`, `POST /api/domains`, `PUT /api/domains/{id}`, `DELETE /api/domains/{id}`
Criteria:
- `GET /api/criteria`, `GET /api/criteria/{id}`, `POST /api/criteria`, `PUT /api/criteria/{id}`, `DELETE /api/criteria/{id}`
Assessments:
- `GET /api/assessments?childId=...&criterionId=...`, `GET /api/assessments/{id}`, `POST /api/assessments`, `PUT /api/assessments/{id}`, `DELETE /api/assessments/{id}`
- `GET /api/children/{childId}/assessment-history?criterionId=...`

Assessment `Result` is boolean: `true` means achieved; `false` means not achieved. No row means not yet assessed.

## Database initialization
The API calls `EnsureCreatedAsync()` at startup so a fresh local database works immediately. For production, replace this with reviewed EF Core migrations managed by the deployment pipeline.
