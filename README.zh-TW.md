# ghlearning-grpc-healthchecks-sample

[![.NET](https://github.com/gordon-hung/ghlearning-grpc-healthchecks-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-grpc-healthchecks-sample/actions/workflows/dotnet.yml) [![codecov](https://codecov.io/github/gordon-hung/ghlearning-grpc-healthchecks-sample/graph/badge.svg)](https://codecov.io/github/gordon-hung/ghlearning-grpc-healthchecks-sample)

[English](README.md) | **繁體中文**

提供標準 **gRPC 健康檢查協定** 的 gRPC 服務，以及呼叫它的 Web API 用戶端。

應用程式以 gRPC 服務的形式公開健康檢查，通常由外部監控服務用來檢查應用程式狀態。此服務可設定用於多種即時監控情境：

- **健康探測**：供容器協調器與負載平衡器使用。例如 Kubernetes 支援 gRPC liveness、readiness 與 startup probe，可依結果重新導向流量或重新啟動不健康的容器。
- **資源監控**：檢查記憶體、磁碟與其他實體伺服器資源是否健康。
- **相依性檢查**：測試應用程式的相依項目（例如資料庫與外部端點）是否可用且運作正常。

## 專案

| 專案 | 角色 |
|---|---|
| `GHLearning.GrpcHealthChecksSample.GrpcService` | 提供 `greet.Greeter` 服務的 gRPC 伺服器（`Protos/greet.proto`）。`AddGrpcHealthChecks` 將 `greet.Greeter` 的健康狀態對應到標記為 `greeter` 的檢查，`MapGrpcHealthChecksService` 公開 `grpc.health.v1.Health`。 |
| `GHLearning.GrpcHealthChecksSample.WebApi` | 透過具型別用戶端呼叫 gRPC 服務的 Web API，含記錄、追蹤與錯誤處理 interceptor。 |

### Web API 端點

| 方法 | 路徑 | 說明 |
|---|---|---|
| `GET` | `/api/Greeter/SayHello` | 呼叫 `Greeter.SayHello` |
| `GET` | `/api/Health/Check` | gRPC 伺服器整體健康狀態 |
| `GET` | `/api/Health/check/greet-greeter` | `greet.Greeter` 服務的健康狀態 |

## 快速開始

需求：[.NET 11 SDK](https://dotnet.microsoft.com/download)。先啟動 gRPC 服務，再啟動 Web API（gRPC 位址設定於 Web API 的 `appsettings.json`）。

```bash
dotnet build
dotnet test
dotnet run --project src/GHLearning.GrpcHealthChecksSample.GrpcService
dotnet run --project src/GHLearning.GrpcHealthChecksSample.WebApi
```

執行測試不需要啟動伺服器：gRPC 服務在記憶體內執行，Web API 則使用替身用戶端。

## 其他資源

- [ASP.NET Core 健康檢查](https://learn.microsoft.com/zh-tw/aspnet/core/host-and-deploy/health-checks)
- [gRPC 健康檢查協定](https://github.com/grpc/grpc/blob/master/doc/health-checking.md)
- [Grpc.AspNetCore.HealthChecks](https://www.nuget.org/packages/Grpc.AspNetCore.HealthChecks)
- [Grpc.HealthCheck](https://www.nuget.org/packages/Grpc.HealthCheck)

## 給 AI agent

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
