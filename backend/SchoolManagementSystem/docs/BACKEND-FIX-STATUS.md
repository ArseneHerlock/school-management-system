# Backend integration fix status

- Exactly one solution file is retained: `SchoolManagementSystem.slnx`.
- No EF Core migration file or domain entity/model file was modified by this integration pass.
- All 13 API services expose an authenticated gRPC status endpoint (`StatusService/GetStatus`). ParentService and ScheduleService retain their existing domain gRPC services.
- All 13 API services contain JWT bearer authentication configuration with the common issuer/audience/key contract.
- All 13 API services contain RabbitMQ publisher infrastructure and RabbitMQ configuration.
- Kestrel is configured for HTTP/1.1 + HTTP/2 so REST and gRPC can coexist on the container endpoint.
- GradeService now contains the missing JWT configuration.
- CommunicationService now registers JWT bearer authentication and has `GET /api/Conversations/mine`; conversation creation uses the authenticated user as UserA and conversation reads are participant-scoped.
- ParentService has `GET /api/parents/me` for the authenticated parent account.
- ParentService performs an idempotent PostgreSQL compatibility check to add the missing `PhuHuynh.CCCD` column when an existing database predates that property. This is deliberately not an EF migration.
- AttendanceService provides `GET /api/DiemDanh/today/{hocSinhId}`, `GET /api/DiemDanh/history/{hocSinhId}`, and structured `GET /api/DiemDanh/monthly/{hocSinhId}` using the existing `DiemDanhs` table; the legacy `thongke` endpoint remains for compatibility.
- StudentService exposes `GET /api/students/parent/{parentId}` using the existing parent relation service.
- CommunicationService restricts message history to conversation participants.

- The API Gateway is a functional YARP reverse proxy with REST routes for all 13 services and dedicated `/grpc/<service>/...` forwarding routes for service-status gRPC calls. It listens on HTTP/8081 with HTTP/1.1 + HTTP/2 and forwards the bearer token unchanged to downstream services.
- The Gateway has its own liveness endpoint at `GET /health` and uses the same JWT issuer/audience/signing-key contract when authentication is needed at the gateway layer.
- Shared Contracts contains the cross-service parent and schedule gRPC contracts. Shared BuildingBlocks contains only reusable, framework-neutral primitives so services remain independently deployable.
- The Gateway container configuration targets Linux containers and includes a dedicated Dockerfile.

## Verification limitation
The build was not executed in this packaging environment because the .NET SDK is not installed here. The package structure and source edits were validated statically; run `dotnet restore` and `dotnet build SchoolManagementSystem.slnx` on a machine with the required SDKs.

- GradeService manages the existing `Khoi` (grade-level) domain. Student score APIs were not fabricated because the source package contains no student-grade entity, table, DTO, or migration for that business concept.
- StudentService already exposes the existing parent-child relation endpoint `GET /api/students/parent/{parentId}`; a separate `my-children` endpoint was not added because resolving the authenticated account to a parent ID requires a contract change outside the allowed `Services/` scope.
