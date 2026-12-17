import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SeniorLabService } from './services/senior-lab.service';
import {
  BatchJobDto,
  BatchStrategy,
  ObservabilitySnapshotDto,
  OrderDto,
  ProblemDetails,
  StudyTopicDto
} from './models/lab.models';

type TabKey = 'architecture' | 'parallelism' | 'observability' | 'orders' | 'study';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent implements OnInit, OnDestroy {
  private readonly api = inject(SeniorLabService);
  private pollTimer?: ReturnType<typeof setInterval>;

  readonly activeTab = signal<TabKey>('architecture');
  readonly correlationId = this.api.lastCorrelationId;

  readonly orders = signal<OrderDto[]>([]);
  readonly batchJobs = signal<BatchJobDto[]>([]);
  readonly observability = signal<ObservabilitySnapshotDto | null>(null);
  readonly studyTopics = signal<StudyTopicDto[]>([]);

  readonly errorBanner = signal<string | null>(null);
  readonly successBanner = signal<string | null>(null);
  readonly autoRefresh = signal<boolean>(true);

  // Batch job form
  batchName = 'Processamento em Lote — NF-e & Eventos';
  batchTotalItems = 5000;
  batchParallelism = 8;
  batchStrategy: BatchStrategy = 'ChannelPipeline';
  batchWorkUs = 120;

  // Order form
  orderCustomer = 'Tech Enterprise S.A.';
  orderCurrency = 'BRL';
  orderSku = 'LAB-1001';
  orderProduct = 'Consultoria Arquitetura .NET 8';
  orderQuantity = 2;
  orderUnitPrice = 850.0;

  // Study log form
  selectedTopicId = signal<string | null>(null);
  studyLogNotes = '';
  studyLogMinutes = 45;

  readonly studyProgress = computed(() => {
    const topics = this.studyTopics();
    if (topics.length === 0) return 0;
    const completed = topics.filter((t) => t.isCompleted).length;
    return Math.round((completed / topics.length) * 100);
  });

  readonly completedTopicsCount = computed(
    () => this.studyTopics().filter((t) => t.isCompleted).length
  );

  readonly maxThroughput = computed(() => {
    const completed = this.batchJobs().filter((j) => j.status === 'Completed');
    if (completed.length === 0) return 1;
    return Math.max(...completed.map((j) => j.itemsPerSecond), 1);
  });

  readonly bestSpeedup = computed(() => {
    const completed = this.batchJobs().filter((j) => j.status === 'Completed');
    const baseline = completed.find((j) => j.strategy === 'SequentialBaseline');
    const fastestParallel = completed
      .filter((j) => j.strategy !== 'SequentialBaseline')
      .sort((a, b) => b.itemsPerSecond - a.itemsPerSecond)[0];

    if (!baseline || !fastestParallel || baseline.itemsPerSecond <= 0) return null;
    return (fastestParallel.itemsPerSecond / baseline.itemsPerSecond).toFixed(1);
  });

  readonly architectureLayers = [
    {
      name: 'SeniorLab.Domain',
      badge: 'Zero Dependências',
      color: '#38bdf8',
      items: [
        'Aggregate Roots (Order, BatchJob, StudyTopic) com invariantes protegidas',
        'Value Objects imutáveis (Money, Sku) com validação via Result<T>',
        'Domain Events (OrderCreatedDomainEvent, OrderCompletedDomainEvent)',
        'Contratos de Repositório (DIP — Dependency Inversion Principle)'
      ]
    },
    {
      name: 'SeniorLab.Application',
      badge: 'CQRS & Casos de Uso',
      color: '#a855f7',
      items: [
        'Separação explícita ICommand<T> / IQuery<T> e Handlers (SRP)',
        'Abstrações de paralelismo (IBatchProcessor, IBatchProcessorFactory, IBatchJobQueue)',
        'Orquestração de Domain Events e Telemetria sem acoplar à infraestrutura',
        'Fluxo funcional com Result<T> sem usar Exceptions para regra de negócio'
      ]
    },
    {
      name: 'SeniorLab.Infrastructure',
      badge: 'Paralelismo & OTel',
      color: '#22c55e',
      items: [
        'System.Threading.Channels com BoundedChannelOptions (Backpressure)',
        'Parallel.ForEachAsync + Interlocked lock-free + BackgroundService',
        'OpenTelemetry Tracing (ActivitySource), Metrics (Meter) e OTLP Exporter',
        'Repositórios thread-safe (ConcurrentDictionary) prontos para troca por EF Core/Postgres'
      ]
    },
    {
      name: 'SeniorLab.Api + Angular 19',
      badge: 'Resiliência & Signals',
      color: '#f59e0b',
      items: [
        'GlobalExceptionHandler + RFC 7807 ProblemDetails com TraceId',
        'Serilog estruturado + X-Correlation-Id propagado end-to-end',
        'Rate Limiting (FixedWindow) + Health Checks (/health/live e /health/ready)',
        'Angular 19 Standalone Components + Signals + Testes de Arquitetura xUnit'
      ]
    }
  ];

  readonly solidPractices = [
    { letter: 'S', title: 'Single Responsibility', file: 'OrderUseCases.cs', desc: 'Cada Command/Query Handler executa exatamente um caso de uso.' },
    { letter: 'O', title: 'Open/Closed', file: 'BatchProcessors.cs', desc: 'Novas estratégias de paralelismo implementam IBatchProcessor sem alterar callers.' },
    { letter: 'L', title: 'Liskov Substitution', file: 'BatchProcessorFactory', desc: 'Qualquer IBatchProcessor (Channel, ParallelForEach, Sequential) é intercambiável.' },
    { letter: 'I', title: 'Interface Segregation', file: 'Messaging.cs', desc: 'Interfaces enxutas: ICommandHandler, IQueryHandler, IBatchJobQueue.' },
    { letter: 'D', title: 'Dependency Inversion', file: 'ArchitectureTests.cs', desc: 'Domain/Application definem interfaces; testes de arquitetura garantem a regra.' }
  ];

  ngOnInit(): void {
    this.loadAll();
    this.pollTimer = setInterval(() => {
      if (!this.autoRefresh()) return;
      if (this.activeTab() === 'parallelism') {
        this.refreshBatchJobs();
      } else if (this.activeTab() === 'observability') {
        this.refreshObservability();
      }
    }, 2000);
  }

  ngOnDestroy(): void {
    if (this.pollTimer) clearInterval(this.pollTimer);
  }

  setTab(tab: TabKey): void {
    this.activeTab.set(tab);
    this.errorBanner.set(null);
    if (tab === 'parallelism') this.refreshBatchJobs();
    if (tab === 'observability') this.refreshObservability();
    if (tab === 'orders') this.refreshOrders();
    if (tab === 'study') this.refreshStudyTopics();
  }

  loadAll(): void {
    this.refreshOrders();
    this.refreshBatchJobs();
    this.refreshObservability();
    this.refreshStudyTopics();
  }

  refreshOrders(): void {
    this.api.getOrders().subscribe({
      next: (data) => this.orders.set(data),
      error: (err) => this.handleHttpError(err)
    });
  }

  refreshBatchJobs(): void {
    this.api.getBatchJobs().subscribe({
      next: (data) => this.batchJobs.set(data),
      error: (err) => this.handleHttpError(err)
    });
  }

  refreshObservability(): void {
    this.api.getObservability().subscribe({
      next: (data) => this.observability.set(data),
      error: (err) => this.handleHttpError(err)
    });
  }

  refreshStudyTopics(): void {
    this.api.getStudyTopics().subscribe({
      next: (data) => this.studyTopics.set(data),
      error: (err) => this.handleHttpError(err)
    });
  }

  launchBatchJob(): void {
    this.clearBanners();
    this.api.startBatchJob({
      name: this.batchName,
      totalItems: Number(this.batchTotalItems),
      maxDegreeOfParallelism: Number(this.batchParallelism),
      strategy: this.batchStrategy,
      simulatedWorkMicroseconds: Number(this.batchWorkUs)
    }).subscribe({
      next: (job) => {
        this.successBanner.set(`Job "${job.name}" enfileirado (${job.strategy}) no Bounded Channel.`);
        this.refreshBatchJobs();
      },
      error: (err) => this.handleHttpError(err)
    });
  }

  runBenchmarkSuite(): void {
    this.clearBanners();
    const strategies: { name: string; strategy: BatchStrategy; workers: number }[] = [
      { name: 'Benchmark 1 — Baseline Sequencial', strategy: 'SequentialBaseline', workers: 1 },
      { name: 'Benchmark 2 — Parallel.ForEachAsync (8w)', strategy: 'ParallelForEachAsync', workers: 8 },
      { name: 'Benchmark 3 — Channel Pipeline (8w)', strategy: 'ChannelPipeline', workers: 8 }
    ];

    for (const s of strategies) {
      this.api.startBatchJob({
        name: s.name,
        totalItems: 4000,
        maxDegreeOfParallelism: s.workers,
        strategy: s.strategy,
        simulatedWorkMicroseconds: 80
      }).subscribe({
        next: () => this.refreshBatchJobs(),
        error: (err) => this.handleHttpError(err)
      });
    }
    this.successBanner.set('Suite comparativa disparada (Sequencial vs Parallel.ForEachAsync vs Channels).');
  }

  createOrder(): void {
    this.clearBanners();
    this.api.createOrder({
      customerName: this.orderCustomer,
      currency: this.orderCurrency,
      items: [
        {
          sku: this.orderSku,
          productName: this.orderProduct,
          quantity: Number(this.orderQuantity),
          unitPrice: Number(this.orderUnitPrice)
        }
      ]
    }).subscribe({
      next: (order) => {
        this.successBanner.set(`Pedido ${order.id.slice(0, 8)} criado via DDD Aggregate + DomainEvent!`);
        this.refreshOrders();
        this.refreshObservability();
      },
      error: (err) => this.handleHttpError(err)
    });
  }

  completeOrder(id: string): void {
    this.clearBanners();
    this.api.completeOrder(id).subscribe({
      next: () => {
        this.successBanner.set('Pedido concluído com sucesso.');
        this.refreshOrders();
      },
      error: (err) => this.handleHttpError(err)
    });
  }

  toggleTopic(id: string): void {
    this.api.toggleStudyTopic(id).subscribe({
      next: () => this.refreshStudyTopics(),
      error: (err) => this.handleHttpError(err)
    });
  }

  openLogForm(id: string): void {
    this.selectedTopicId.set(this.selectedTopicId() === id ? null : id);
    this.studyLogNotes = '';
    this.studyLogMinutes = 45;
  }

  submitStudyLog(topicId: string): void {
    this.clearBanners();
    this.api.addStudyLog(topicId, this.studyLogNotes, Number(this.studyLogMinutes)).subscribe({
      next: () => {
        this.successBanner.set('Registro de estudo diário salvo!');
        this.selectedTopicId.set(null);
        this.refreshStudyTopics();
      },
      error: (err) => this.handleHttpError(err)
    });
  }

  getBarWidth(itemsPerSecond: number): number {
    return Math.min(100, Math.max(6, Math.round((itemsPerSecond / this.maxThroughput()) * 100)));
  }

  tagEntries(tags: Record<string, string>): { key: string; value: string }[] {
    return Object.entries(tags).map(([key, value]) => ({ key, value }));
  }

  private clearBanners(): void {
    this.errorBanner.set(null);
    this.successBanner.set(null);
  }

  private handleHttpError(err: { error?: ProblemDetails; message?: string }): void {
    const problem = err?.error;
    if (problem?.detail) {
      this.errorBanner.set(`[${problem.title ?? 'Erro'}] ${problem.detail}`);
    } else {
      this.errorBanner.set(err?.message ?? 'Falha ao comunicar com a API .NET 8.');
    }
  }
}
