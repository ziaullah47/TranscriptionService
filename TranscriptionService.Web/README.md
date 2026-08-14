# TranscriptionService

Short, summary of the project and key design decisions.

## Overview

`TranscriptionService` is an ASP.NET Core (.NET 9) web application that provides transcription functionality. The codebase is organized to prioritize clarity, testability, and maintainability.

## Design Goals

- Keep the codebase modular and easy to reason about.
- Make components testable with clear separations of concern.
- Support scalable background processing for long-running transcription tasks.
- Keep infrastructure concerns (storage, secrets, queues) configurable so the app can run locally, in containers, or in cloud environments.

## Key Design Decisions

- Layered architecture: separate `API / Web`, `Application / Services`, `Domain`, and `Infrastructure` concerns to enforce single responsibility and make testing easier.
- Dependency Injection: rely on the built-in DI container to register abstractions (interfaces) and their implementations to make system components swappable and mockable.
- Asynchronous, non-blocking operations: transcription and I/O paths use async APIs to maximize throughput and responsiveness.
- Background processing: long-running transcription tasks are handled by background workers or queued jobs to keep HTTP responses fast and resilient.
- DTOs and mapping: use DTOs at boundaries (API, persistence) to decouple domain models from external contracts.
- Configuration and secrets: avoid hard-coding; use `appsettings.json`, environment variables, and secret stores (e.g., user secrets or Key Vault) depending on environment.
- Observability: include structured logging and metrics hooks so the system can be monitored and debugged in production.
- Security: validate and sanitize inputs, protect endpoints, and keep credentials out of the repo.

## Common Patterns

- SOLID principles to keep classes focused and small.
- Use interfaces for external dependencies (storage, speech/AI services) to allow easy mocking in unit tests.
- Explicit boundaries between synchronous request handling and asynchronous background work.

## Running the project (developer notes)

1. Build: `dotnet build`
2. Run: `dotnet run` in the `TranscriptionService.Web` project folder, or use your IDE run configuration.
3. Configuration: set required connection strings and service keys via environment variables or `appsettings.Development.json` / user secrets.

## Testing & CI

- Unit tests should target application logic and use mocks/stubs for infrastructure.
- Integration tests can validate end-to-end flows against test doubles for external services.
- CI should run builds, tests, and static analyzers on each pull request.

## Deployment

- The app is designed to be containerized and deployed to cloud platforms (AKS, App Service) or used with serverless/managed speech services depending on scale and cost requirements.
