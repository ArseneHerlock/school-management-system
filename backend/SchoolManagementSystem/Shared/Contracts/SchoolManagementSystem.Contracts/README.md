# SchoolManagementSystem.Contracts

Shared gRPC contracts used for cross-service communication.

- `Protos/parent.proto` — parent lookup/existence contract.
- `Protos/schedule.proto` — schedule lookup/upcoming-schedule contract.

The service-specific health/status gRPC contract remains local to each API because every microservice owns and exposes its own status endpoint.
