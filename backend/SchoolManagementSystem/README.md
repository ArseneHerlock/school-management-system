# SchoolManagementSystem Backend

This package contains the backend source for the school-management system: API Gateway, 13 microservices, shared building blocks/contracts, EF Core migrations, Dockerfiles, and the API inventory.

## Services

- AttendanceService
- AuthService
- BillingService
- ClassService
- CommunicationService
- GradeService
- HealthService
- MediaService
- NewsService
- ParentService
- ScheduleService
- StaffService
- StudentService

## Important changes in this package

- StudentService UUID fields are mapped as `Guid` to match PostgreSQL `uuid`.
- JWT authentication is enabled consistently across protected APIs.
- Role names are aligned with AuthService: `ADMIN`, `PHU_HUYNH`, `GIAO_VIEN`, `NHAN_SU`.
- Mutating endpoints have explicit role restrictions where the domain requires them.
- Billing now exposes read endpoints for billing records, invoices, payments and refunds in addition to write operations.
- Billing returns structured HTTP errors instead of leaking exception stack traces.
- Schedule no longer seeds fake UI/sample events on startup.
- CORS is restricted to the local frontend origins used by the project.
- Health endpoints are available at `/health` for service liveness checks.
- Development-only WeatherForecast sample endpoints were removed from the product surface.

## Local configuration

Connection strings, JWT signing keys, admin credentials, RabbitMQ settings and storage paths should be supplied through environment-specific configuration or secret storage in a real deployment. Do not commit production secrets to source control.

## Validation

The source package was statically audited and updated. The execution environment used for this packaging task does not contain the .NET SDK, so a full `dotnet build`/`dotnet test` could not be executed here. Run the following on a machine with the required .NET SDKs:

```powershell
dotnet restore SchoolManagementSystem.slnx
dotnet build SchoolManagementSystem.slnx -c Release
```

See `docs/API-INVENTORY.md` for the controller/API inventory.
