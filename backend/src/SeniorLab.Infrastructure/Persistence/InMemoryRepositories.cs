using System.Collections.Concurrent;
using SeniorLab.Domain.BatchJobs;
using SeniorLab.Domain.Orders;
using SeniorLab.Domain.Study;

namespace SeniorLab.Infrastructure.Persistence;

public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public InMemoryOrderRepository()
    {
        SeedInitialOrders();
    }

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _orders.TryGetValue(id, out var order);
        return Task.FromResult(order);
    }

    public Task<IReadOnlyList<Order>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Order>>(_orders.Values.ToList());

    private void SeedInitialOrders()
    {
        var order1 = Order.Create("Arquitetura Enterprise Ltda", "BRL", [
            (Sku.Create("LAB-1001").Value, "Licença OpenTelemetry Enterprise", 2, Money.Create(499.90m, "BRL").Value),
            (Sku.Create("DDD-2040").Value, "Workshop DDD & Clean Architecture", 1, Money.Create(1250.00m, "BRL").Value)
        ]).Value;
        order1.MarkAsCompleted();
        order1.ClearDomainEvents();
        _orders[order1.Id] = order1;

        var order2 = Order.Create("Cloud Scale Systems", "USD", [
            (Sku.Create("PAR-3010").Value, "Cluster High-Throughput Workers", 4, Money.Create(320.00m, "USD").Value)
        ]).Value;
        order2.ClearDomainEvents();
        _orders[order2.Id] = order2;
    }
}

public sealed class InMemoryBatchJobRepository : IBatchJobRepository
{
    private readonly ConcurrentDictionary<Guid, BatchJob> _jobs = new();

    public Task AddAsync(BatchJob job, CancellationToken cancellationToken = default)
    {
        _jobs[job.Id] = job;
        return Task.CompletedTask;
    }

    public Task<BatchJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _jobs.TryGetValue(id, out var job);
        return Task.FromResult(job);
    }

    public Task<IReadOnlyList<BatchJob>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BatchJob>>(_jobs.Values.ToList());
}

public sealed class InMemoryStudyTopicRepository : IStudyTopicRepository
{
    private readonly ConcurrentDictionary<Guid, StudyTopic> _topics = new();

    public InMemoryStudyTopicRepository()
    {
        var seed = new[]
        {
            new StudyTopic(Guid.NewGuid(), 1, "Clean Code", "Result Pattern sem Exceptions de Controle de Fluxo",
                "Substituir exceções previsíveis por Result<T> e Error tipado, mantendo fluxos explícitos e rápidos.",
                "backend/src/SeniorLab.Domain/Abstractions/Result.cs",
                "Em APIs de alto throughput, lançar exceptions para validação custa stack trace + alocações; use Result<T> e mapeie para ProblemDetails (RFC 7807).", true),

            new StudyTopic(Guid.NewGuid(), 2, "DDD", "Aggregate Roots, Value Objects e Invariantes",
                "Encapsular regras de negócio dentro de Value Objects (Money, Sku) e Aggregate Roots (Order) com construtores privados.",
                "backend/src/SeniorLab.Domain/Orders/Order.cs",
                "Nunca exponha setters públicos em agregados; toda transição de estado deve passar por métodos que validam invariantes e disparam Domain Events.", true),

            new StudyTopic(Guid.NewGuid(), 3, "SOLID", "Strategy + Factory + DIP para Extensibilidade (OCP/DIP)",
                "Adicionar novas estratégias de processamento paralelo sem alterar os casos de uso ou controllers.",
                "backend/src/SeniorLab.Infrastructure/Parallelism/BatchProcessors.cs",
                "Dependa sempre de abstrações definidas na camada interna (Domain/Application) e resolva implementações via DI.", false),

            new StudyTopic(Guid.NewGuid(), 4, "Paralelismo", "System.Threading.Channels com Backpressure",
                "Pipeline Produtor/Consumidor assíncrono com BoundedChannelOptions para evitar explosão de memória sob carga.",
                "backend/src/SeniorLab.Infrastructure/Parallelism/BatchProcessors.cs",
                "Prefira Bounded Channels ao invés de Task.Run irrestrito; backpressure protege GC, ThreadPool e downstream.", false),

            new StudyTopic(Guid.NewGuid(), 5, "Paralelismo", "Parallel.ForEachAsync e Operações Lock-Free",
                "Controlar concorrência com MaxDegreeOfParallelism e evitar contenção de locks usando Interlocked.",
                "backend/src/SeniorLab.Infrastructure/Parallelism/BatchProcessors.cs",
                "Sempre propague CancellationToken e meça o speedup real comparando contra o baseline sequencial.", false),

            new StudyTopic(Guid.NewGuid(), 6, "Observabilidade", "OpenTelemetry: Traces, Métricas e Logs Estruturados",
                "Instrumentar ActivitySource, Meter (Counter/Histogram), Serilog e X-Correlation-Id de ponta a ponta.",
                "backend/src/SeniorLab.Infrastructure/Observability/TelemetryConstants.cs",
                "Observabilidade não é só log: correlacione TraceId nos logs com spans distribuídos no Jaeger e métricas no Prometheus.", false),

            new StudyTopic(Guid.NewGuid(), 7, "Resiliência", "Rate Limiting, Health Checks e ProblemDetails (RFC 7807)",
                "Proteger endpoints contra picos, expor /health/live e /health/ready para Kubernetes e padronizar erros HTTP.",
                "backend/src/SeniorLab.Api/Program.cs",
                "Separe liveness (processo vivo) de readiness (dependências prontas) para deploys zero-downtime.", false),

            new StudyTopic(Guid.NewGuid(), 8, "Testes", "Testes de Unidade + Testes de Arquitetura com xUnit",
                "Garantir automaticamente no CI que Domain nunca referencia Infrastructure e que invariantes nunca quebram.",
                "backend/tests/SeniorLab.Tests/ArchitectureTests.cs",
                "Arquitetura sem teste vira documentação desatualizada; valide regras de dependência em todo build.", false),

            new StudyTopic(Guid.NewGuid(), 9, "Docker & DevOps", "Multi-stage Builds, Non-Root Containers e Compose",
                "Empacotar API .NET 8 e SPA Angular (Nginx) com imagens enxutas, usuário não-root e stack OTel completa.",
                "docker-compose.yml",
                "Use imagens alpine/chiseled, separe restore de build para cache de layers e configure HEALTHCHECK no Dockerfile.", false),

            new StudyTopic(Guid.NewGuid(), 10, "Angular Moderno", "Standalone Components, Signals e Computed State",
                "Gerenciamento de estado reativo e sem boilerplate usando signal(), computed() e HttpClient tipado.",
                "frontend/src/app/app.component.ts",
                "Combine Signals para estado síncrono de UI com RxJS para streams assíncronos e polling resiliente.", false)
        };

        foreach (var topic in seed)
        {
            _topics[topic.Id] = topic;
        }
    }

    public Task<IReadOnlyList<StudyTopic>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StudyTopic>>(_topics.Values.ToList());

    public Task<StudyTopic?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _topics.TryGetValue(id, out var topic);
        return Task.FromResult(topic);
    }
}
