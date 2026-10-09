# LearningService (.NET 10)

Microservice for learning products and monthly Good Child records/flowers.

## Projects

- `LearningService.Domain`: entities and enums.
- `LearningService.Application`: DTOs and application interfaces.
- `LearningService.Infrastructure`: EF Core/PostgreSQL, gRPC clients and RabbitMQ publisher.
- `LearningService.API`: REST API, JWT authorization and gRPC endpoints.

## Dependency on shared contracts

This service intentionally reuses the existing project in the main repository:

`Shared/Contracts/SchoolManagementSystem.Contracts/SchoolManagementSystem.Contracts.csproj`

That project contains `parent.proto` and `student_access.proto`. Do not copy duplicate contracts into this service. Extract this folder to:

`backend/SchoolManagementSystem/Services/LearningService`

so the relative project references resolve.

## Build

From `backend/SchoolManagementSystem`:

```powershell
dotnet restore .\Services\LearningService\LearningService.API\LearningService.API.csproj
dotnet build .\Services\LearningService\LearningService.API\LearningService.API.csproj
```

## Configuration

Set the values in `.env.example` as environment variables or update `LearningService.API/appsettings.json`:

- `ConnectionStrings:LearningDatabase`
- `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`
- `Grpc:ParentAddress` (ParentService gRPC/HTTP2 endpoint)
- `Grpc:StudentAddress` (StudentService gRPC/HTTP2 endpoint)
- `RabbitMQ:*`

The gRPC addresses must point to the services' HTTP/2 listeners, not their REST HTTP/1.1 listeners.

## Database

The initial migration is under `LearningService.Infrastructure/Persistence/Migrations`. Apply migrations using the EF Core tools from the repository environment before using the API.

## Main endpoints

- `GET/POST /api/learning/products`
- `GET/PUT/DELETE /api/learning/products/{id}`
- `GET/POST /api/learning/good-child-records`
- `GET /api/learning/good-child-records/{id}`
- `PUT /api/learning/good-child-records/{id}/teacher-comment`
- `PUT /api/learning/good-child-records/{id}/parent-feedback`
- `POST /api/learning/good-child-records/{id}/flowers`
- `GET /api/learning/good-child-records/{id}/flowers`
- `POST /api/learning/good-child-records/{id}/flowers/{flowerId}/revoke`

Roles currently used: `ADMIN`, `GIAO_VIEN`, `PHU_HUYNH`, `NHAN_SU`. Parent access is checked through ParentService and StudentService gRPC contracts.
