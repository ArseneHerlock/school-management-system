# SchoolManagementSystem.BuildingBlocks

Shared cross-cutting primitives that are safe to reference from multiple backend projects.

The current backend keeps service-specific JWT, RabbitMQ and EF Core wiring inside each service so that a service remains independently deployable. This project is intentionally limited to framework-neutral shared primitives rather than forcing unrelated services to depend on a large common runtime module.
