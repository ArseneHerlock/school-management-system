# API Gateway

The gateway is the single HTTP entry point for the backend. It uses YARP to forward REST requests to all 13 microservices and provides explicit gRPC forwarding prefixes.

## Local

- HTTP: `http://localhost:8081`
- Liveness: `GET /health`
- Service destinations default to the local development ports used by the backend.

## Docker

Run the gateway with `ASPNETCORE_ENVIRONMENT=Docker` on the same Docker network as the services. `appsettings.Docker.json` then resolves the service container names on port `8080`.

## REST routing

`/api/Auth`, `/api/DiemDanh`, `/api/billing`, `/api/Lop`, `/api/Conversations`, `/api/Messages`, `/api/grades`, `/api/SucKhoe`, `/api/media`, `/api/news`, `/api/parents`, `/api/schedules`, `/api/Staff`, `/api/Position`, `/api/Assignment`, and `/api/students` are forwarded to their corresponding services.

## gRPC routing

Each service-status contract is available through `/grpc/<service>/...`. Parent and Schedule domain gRPC contracts are available through `/grpc/parent-domain/...` and `/grpc/schedule-domain/...`. The gateway removes the gateway-only prefix before forwarding.

Bearer tokens are forwarded to downstream services; the services remain the source of truth for endpoint-level authorization.
