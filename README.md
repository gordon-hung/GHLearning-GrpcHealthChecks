# ghlearning-grpc-healthchecks-sample

[![.NET](https://github.com/gordon-hung/ghlearning-grpc-healthchecks-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-grpc-healthchecks-sample/actions/workflows/dotnet.yml) [![codecov](https://codecov.io/github/gordon-hung/ghlearning-grpc-healthchecks-sample/graph/badge.svg)](https://codecov.io/github/gordon-hung/ghlearning-grpc-healthchecks-sample)

**English** | [繁體中文](README.zh-TW.md)

A gRPC service that exposes the standard **gRPC health checking protocol**, and a Web API client that calls it.

Health checks are exposed by an app as a gRPC service and are typically used by an external monitoring service to check the app's status. The service can be configured for many real-time monitoring scenarios:

- **Health probes** for container orchestrators and load balancers. For example, Kubernetes supports gRPC liveness, readiness and startup probes, and can reroute traffic or restart unhealthy containers based on the result.
- **Resource monitoring** - memory, disk and other physical server resources can be checked for a healthy status.
- **Dependency checks** - test an app's dependencies, such as databases and external endpoints, to confirm they are available and working.

## Projects

| Project | Role |
|---|---|
| `GHLearning.GrpcHealthChecksSample.GrpcService` | gRPC server with the `greet.Greeter` service (`Protos/greet.proto`). `AddGrpcHealthChecks` maps the `greet.Greeter` health status to checks tagged `greeter`, and `MapGrpcHealthChecksService` exposes `grpc.health.v1.Health`. |
| `GHLearning.GrpcHealthChecksSample.WebApi` | Web API that calls the gRPC service through typed clients, with logging, tracing and error-handling interceptors. |

### Web API endpoints

| Method | Path | Description |
|---|---|---|
| `GET` | `/api/Greeter/SayHello` | Calls `Greeter.SayHello` |
| `GET` | `/api/Health/Check` | Overall health of the gRPC server |
| `GET` | `/api/Health/check/greet-greeter` | Health of the `greet.Greeter` service |

## Getting started

Prerequisite: [.NET 11 SDK](https://dotnet.microsoft.com/download). Start the gRPC service first, then the Web API (the gRPC address is configured in the Web API's `appsettings.json`).

```bash
dotnet build
dotnet test
dotnet run --project src/GHLearning.GrpcHealthChecksSample.GrpcService
dotnet run --project src/GHLearning.GrpcHealthChecksSample.WebApi
```

The tests need no running server: the gRPC service is hosted in memory and the Web API uses substituted clients.

## Additional resources

- [Health checks in ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks)
- [gRPC health checking protocol](https://github.com/grpc/grpc/blob/master/doc/health-checking.md)
- [Grpc.AspNetCore.HealthChecks](https://www.nuget.org/packages/Grpc.AspNetCore.HealthChecks)
- [Grpc.HealthCheck](https://www.nuget.org/packages/Grpc.HealthCheck)

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
