export interface OrderItemDto {
  sku: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

export interface OrderDto {
  id: string;
  customerName: string;
  currency: string;
  status: string;
  totalAmount: number;
  createdAtUtc: string;
  items: OrderItemDto[];
}

export interface CreateOrderRequest {
  customerName: string;
  currency: string;
  items: {
    sku: string;
    productName: string;
    quantity: number;
    unitPrice: number;
  }[];
}

export type BatchStrategy = 'ChannelPipeline' | 'ParallelForEachAsync' | 'SequentialBaseline';

export interface BatchJobDto {
  id: string;
  name: string;
  totalItems: number;
  maxDegreeOfParallelism: number;
  strategy: BatchStrategy;
  simulatedWorkMicroseconds: number;
  status: 'Queued' | 'Running' | 'Completed' | 'Failed';
  processedItems: number;
  failedItems: number;
  progressPercentage: number;
  elapsedMilliseconds: number;
  itemsPerSecond: number;
  peakWorkerThreads: number;
  traceId?: string;
  createdAtUtc: string;
  completedAtUtc?: string;
}

export interface StartBatchJobRequest {
  name: string;
  totalItems: number;
  maxDegreeOfParallelism: number;
  strategy: BatchStrategy;
  simulatedWorkMicroseconds: number;
}

export interface TraceSpanDto {
  traceId: string;
  spanId: string;
  operationName: string;
  sourceName: string;
  durationMs: number;
  status: string;
  startTimeUtc: string;
  tags: Record<string, string>;
}

export interface RuntimeMetricsDto {
  managedMemoryMb: number;
  workingSetMb: number;
  threadPoolThreads: number;
  processorCount: number;
  totalOrdersCreated: number;
  totalBatchItemsProcessed: number;
  totalBatchJobsExecuted: number;
  averageBatchThroughputItemsPerSec: number;
  uptime: string;
}

export interface ObservabilitySnapshotDto {
  serviceName: string;
  environment: string;
  healthStatus: string;
  metrics: RuntimeMetricsDto;
  recentTraces: TraceSpanDto[];
}

export interface DailyStudyEntryDto {
  date: string;
  notes: string;
  minutesSpent: number;
}

export interface StudyTopicDto {
  id: string;
  dayNumber: number;
  category: string;
  title: string;
  summary: string;
  codeReference: string;
  seniorPracticeTip: string;
  isCompleted: boolean;
  lastReviewedUtc?: string;
  logs: DailyStudyEntryDto[];
}

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
}
