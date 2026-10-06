# Service directory structure

Each microservice is organized by Clean Architecture layer. Each layer has clear subfolders for its responsibility. Project files remain at the layer root.

- API: Controllers, Grpc, Messaging, Middleware, Configuration, Properties, Http
- Application: DTOs, Interfaces, Services, Validators, Grpc, Configuration, Common
- Domain: Entities, Enums, Interfaces, Common
- Infrastructure: Persistence, Repositories, Grpc, Messaging, Clients, Configuration, Common

No Domain entities or EF migrations were intentionally modified; only physical source-file organization was changed.
