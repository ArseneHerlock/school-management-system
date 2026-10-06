# School Management System — NewsService

News/announcement microservice built with ASP.NET Core, Clean Architecture, EF Core/PostgreSQL, MediatR, RabbitMQ and SignalR.

## Main endpoints

- `GET /api/news`
- `GET /api/news/{id}`
- `POST /api/news` — `ADMIN`, `NHAN_SU`
- `PUT /api/news/{id}` — `ADMIN`, `NHAN_SU`
- `DELETE /api/news/{id}` — `ADMIN`
- `GET /hubs/news` — authenticated SignalR connection
- `GET /health` — liveness
- `GET /health/ready` — database readiness
- `/swagger` — development only

## Realtime news

After a published news item is committed:

1. The application publishes a `CREATED`/`UPDATED`/`DELETED` integration event to RabbitMQ (`news.events`).
2. The API publishes a SignalR event to the appropriate role groups.
3. Clients join only the role group represented by their JWT.

SignalR events:

- `ReceiveNews` — create/update
- `NewsDeleted` — delete

Supported groups:

- `ADMIN`
- `NHAN_SU`
- `PHU_HUYNH`
- `GIAO_VIEN`
- `HOC_SINH`

The SignalR JWT is accepted through `access_token` for `/hubs/news` WebSocket connections.

## Security behavior

- Draft/deleted news is hidden from non-admin/non-staff users.
- Parents, teachers and students only receive their own audience plus `TatCa` news.
- SignalR clients cannot join another role's group.
- Internal exception details and stack traces are not returned to clients.
- Request pagination is limited to 100 items per page.

## Database safety

This revision intentionally does **not** modify:

- Domain entities/models
- EF Core configurations
- Migrations
- Database schema
- Existing table/column/index definitions

No migration is required for these code changes.

## Docker

The Dockerfile targets .NET 8, matching the projects' `net8.0` target framework.

The service intentionally does not contain a database password or JWT signing secret in source control. Provide the following through environment variables in deployment:

```text
ConnectionStrings__NewsDb
Jwt__Key
Jwt__Issuer
Jwt__Audience
RabbitMQ__Host
RabbitMQ__Port
RabbitMQ__Username
RabbitMQ__Password
RabbitMQ__VirtualHost
AllowedOrigins__0
AllowedOrigins__1
```

The service fails fast at startup when `ConnectionStrings__NewsDb` or `Jwt__Key` is missing.

