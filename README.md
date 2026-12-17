# SeniorLab — C# (.NET 8) + Angular 19 | Laboratório de Estudo Diário Sênior

Projeto full-stack de referência para estudo contínuo e evolução diária de boas práticas de engenharia para **Desenvolvedores C# Sênior + Angular**.

## O que este projeto demonstra na prática

| Pilar | Implementação real neste repositório | Onde estudar no código |
|---|---|---|
| **Clean Architecture** | 4 camadas (`Domain -> Application -> Infrastructure -> Api`) com regra de dependência validada em teste | `backend/tests/SeniorLab.Tests/ArchitectureTests.cs` |
| **DDD (Domain-Driven Design)** | Aggregate Roots (`Order`, `BatchJob`, `StudyTopic`), Value Objects (`Money`, `Sku`), invariantes encapsuladas e Domain Events | `backend/src/SeniorLab.Domain/Orders/Order.cs` |
| **Clean Code & Result Pattern** | `Result<T>` e `Error` tipado (sem exceptions para controle de fluxo), mapeado para **RFC 7807 ProblemDetails** | `backend/src/SeniorLab.Domain/Abstractions/Result.cs` |
| **SOLID** | CQRS Handlers (SRP), Strategy + Factory de paralelismo (OCP/LSP), interfaces segregadas (ISP), repositórios invertidos (DIP) | `backend/src/SeniorLab.Application/` |
| **Paralelismo em Grande Escala** | `System.Threading.Channels` (Bounded + Backpressure), `Parallel.ForEachAsync`, `Interlocked` lock-free e `BackgroundService` | `backend/src/SeniorLab.Infrastructure/Parallelism/BatchProcessors.cs` |
| **Observabilidade** | OpenTelemetry Tracing (`ActivitySource`), Metrics (`Meter`), Serilog estruturado, `X-Correlation-Id`, Health Checks e Jaeger OTLP | `backend/src/SeniorLab.Infrastructure/Observability/` |
| **Resiliência HTTP** | Rate Limiting (`FixedWindow`), Global `IExceptionHandler`, `/health/live` e `/health/ready`, Swagger/OpenAPI | `backend/src/SeniorLab.Api/Program.cs` |
| **Angular 19 Moderno** | Standalone Components, Signals (`signal`, `computed`), `@if/@for`, proxy `/api` e dashboard interativo | `frontend/src/app/app.component.ts` |
| **Docker & Evolução Diária** | Dockerfiles multi-stage (non-root), `docker-compose.yml` com Jaeger, CI + workflow diário agendado | `docker-compose.yml`, `.github/workflows/` |

---

## Passo a Passo para Rodar Localmente

### Pré-requisitos
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/)
- (Opcional) Docker & Docker Compose

### 1. Rodar os testes automatizados (Unidade, Paralelismo e Arquitetura)
```bash
cd backend
dotnet test SeniorLab.sln --verbosity normal
```

### 2. Subir a API .NET 8 (porta 5080)
```bash
cd backend/src/SeniorLab.Api
dotnet run --urls http://localhost:5080
```
- Swagger: `http://localhost:5080/swagger`
- Health Check: `http://localhost:5080/health`

### 3. Subir o Frontend Angular 19 (porta 4200)
Em outro terminal:
```bash
cd frontend
npm install
npm start
```
Acesse `http://localhost:4200` (o proxy `proxy.conf.json` redireciona `/api`, `/health` e `/swagger` automaticamente para `http://localhost:5080`).

---

## Passo a Passo com Docker Compose (API + Angular + Jaeger OTLP)

```bash
docker compose up --build
```
- **Dashboard Angular**: `http://localhost:4200`
- **API .NET 8 + Swagger**: `http://localhost:5080/swagger`
- **Jaeger UI (Distributed Tracing OpenTelemetry)**: `http://localhost:16686`

---

## Passo a Passo para Testar a API (curl / Postman)

### 1. Health Check
```bash
curl http://localhost:5080/health
```

### 2. Criar um Pedido válido (DDD Aggregate + Value Objects)
```bash
curl -X POST http://localhost:5080/api/v1/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerName": "Empresa Sênior Ltda",
    "currency": "BRL",
    "items": [
      { "sku": "LAB-1001", "productName": "Arquitetura .NET 8", "quantity": 2, "unitPrice": 500.00 }
    ]
  }'
```

### 3. Testar validação DDD com Result Pattern -> RFC 7807 ProblemDetails (HTTP 400)
```bash
curl -i -X POST http://localhost:5080/api/v1/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerName": "Empresa Sênior Ltda",
    "currency": "BRL",
    "items": [
      { "sku": "INVALIDO", "productName": "Teste", "quantity": 1, "unitPrice": -10 }
    ]
  }'
```

### 4. Disparar processamento paralelo com `System.Threading.Channels`
```bash
curl -X POST http://localhost:5080/api/v1/batches \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Lote 10k Itens",
    "totalItems": 10000,
    "maxDegreeOfParallelism": 8,
    "strategy": "ChannelPipeline",
    "simulatedWorkMicroseconds": 80
  }'
```

### 5. Consultar Telemetria & Spans OpenTelemetry ao vivo
```bash
curl http://localhost:5080/api/v1/observability
```

---

## Rotina de Estudo Diário (Como evoluir este projeto todo dia)

1. Abra a aba **5. Estudo Diário** no dashboard Angular.
2. Escolha 1 tópico do roadmap de 10 dias, abra o arquivo de referência indicado e implemente uma melhoria (ex.: adicionar `PostgreSQL + EF Core`, `Outbox Pattern`, `Polly Resilience`, `Redis Distributed Cache`, `SignalR` para progresso em tempo real, ou `BenchmarkDotNet`).
3. Registre os minutos e o aprendizado no log diário e rode `dotnet test` para garantir que nenhuma regra de arquitetura ou domínio quebrou.
4. O workflow `.github/workflows/daily-study-check.yml` executa automaticamente todos os dias às 08:00 (Brasília) para validar testes, builds e pacotes desatualizados.
