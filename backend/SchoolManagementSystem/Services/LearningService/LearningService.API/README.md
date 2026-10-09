# LearningService

Microservice for learning products and the monthly preschool Good Child book. Follows the existing repository conventions: .NET 10, JWT roles (`ADMIN`, `GIAO_VIEN`, `PHU_HUYNH`, `NHAN_SU`), PostgreSQL/EF Core, gRPC, and the `school.events` RabbitMQ topic exchange.

## Important integration/security note
The uploaded repository did not previously expose a parent-child ownership gRPC contract. This package adds `student_access.proto`, implements it in StudentService, and adds `GetParentByAccountId` to the existing ParentService contract. LearningService uses these gRPC calls to protect parent read/feedback access. Configure the actual HTTP/2 addresses through `Grpc:ParentAddress` and `Grpc:StudentAddress`. Teacher-to-class assignment verification and MediaService media-id existence verification are not exposed as existing gRPC contracts in the supplied source, so they are not yet enforced and must be completed before production deployment.

## Models
- `LearningProduct`: metadata and `MediaId` reference; files remain in MediaService.
- `GoodChildRecord`: one record per child/month/year; unique database index.
- `GoodChildFlower`: daily flower, generated bonus flower, revocation audit trail.

## Run locally
Set `ConnectionStrings__LearningDatabase`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, and `RabbitMQ__*` environment variables. Create/apply migrations from the repository root:

```powershell
dotnet ef migrations add InitialLearning --project Services/LearningService/LearningService.Infrastructure --startup-project Services/LearningService/LearningService.API --output-dir Persistence/Migrations
dotnet ef database update --project Services/LearningService/LearningService.Infrastructure --startup-project Services/LearningService/LearningService.API
dotnet run --project Services/LearningService/LearningService.API
```

## REST endpoints
- `GET/POST /api/learning/products`
- `GET/PUT/DELETE /api/learning/products/{id}`
- `GET/POST /api/learning/good-child-records`
- `GET/DELETE /api/learning/good-child-records/{id}`
- `PUT /api/learning/good-child-records/{id}/teacher-comment`
- `PUT /api/learning/good-child-records/{id}/parent-feedback` (blocked pending ownership gRPC)
- `POST /api/learning/good-child-records/{id}/flowers`
- `GET /api/learning/good-child-records/{id}/flowers`
- `POST /api/learning/good-child-records/{id}/flowers/{flowerId}/revoke`

## gRPC
- `LearningStatus.GetStatus`
- `LearningQuery.GetGoodChildSummary`

## RabbitMQ event routing keys
`learning.product.created`, `learning.product.updated`, `learning.product.deleted`, `learning.good-child-record.created`, `learning.good-child-record.deleted`, `learning.good-child-record.teacher-comment-updated`, `learning.good-child-flower.awarded`, `learning.good-child-flower.revoked`.

## Flower business rule
Every four active daily flowers are represented by one bonus flower. Daily flower history is retained. Flower revocation is audited. The service blocks revoking a daily flower once a bonus flower exists because an explicit reversal workflow is needed to keep the audit ledger consistent.

## Build
The packaging environment has no .NET SDK, so `dotnet build` and integration tests must be run on a machine with .NET 10 SDK. See root README for repository-wide conventions.
