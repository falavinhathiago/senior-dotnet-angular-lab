import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpResponse } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import {
  BatchJobDto,
  CreateOrderRequest,
  ObservabilitySnapshotDto,
  OrderDto,
  StartBatchJobRequest,
  StudyTopicDto
} from '../models/lab.models';

@Injectable({ providedIn: 'root' })
export class SeniorLabService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  readonly lastCorrelationId = signal<string>('—');

  private captureCorrelation<T>(obs: Observable<HttpResponse<T>>): Observable<T> {
    return new Observable<T>((subscriber) => {
      obs.subscribe({
        next: (res) => {
          const cid = res.headers.get('X-Correlation-Id');
          if (cid) this.lastCorrelationId.set(cid);
          subscriber.next(res.body as T);
        },
        error: (err) => subscriber.error(err),
        complete: () => subscriber.complete()
      });
    });
  }

  getOrders(): Observable<OrderDto[]> {
    return this.captureCorrelation(
      this.http.get<OrderDto[]>(`${this.baseUrl}/orders`, { observe: 'response' })
    );
  }

  createOrder(payload: CreateOrderRequest): Observable<OrderDto> {
    return this.captureCorrelation(
      this.http.post<OrderDto>(`${this.baseUrl}/orders`, payload, { observe: 'response' })
    );
  }

  completeOrder(id: string): Observable<OrderDto> {
    return this.captureCorrelation(
      this.http.post<OrderDto>(`${this.baseUrl}/orders/${id}/complete`, {}, { observe: 'response' })
    );
  }

  getBatchJobs(): Observable<BatchJobDto[]> {
    return this.captureCorrelation(
      this.http.get<BatchJobDto[]>(`${this.baseUrl}/batches`, { observe: 'response' })
    );
  }

  startBatchJob(payload: StartBatchJobRequest): Observable<BatchJobDto> {
    return this.captureCorrelation(
      this.http.post<BatchJobDto>(`${this.baseUrl}/batches`, payload, { observe: 'response' })
    );
  }

  getObservability(): Observable<ObservabilitySnapshotDto> {
    return this.captureCorrelation(
      this.http.get<ObservabilitySnapshotDto>(`${this.baseUrl}/observability`, { observe: 'response' })
    );
  }

  getStudyTopics(): Observable<StudyTopicDto[]> {
    return this.captureCorrelation(
      this.http.get<StudyTopicDto[]>(`${this.baseUrl}/study`, { observe: 'response' })
    );
  }

  toggleStudyTopic(id: string): Observable<StudyTopicDto> {
    return this.captureCorrelation(
      this.http.post<StudyTopicDto>(`${this.baseUrl}/study/${id}/toggle`, {}, { observe: 'response' })
    );
  }

  addStudyLog(id: string, notes: string, minutesSpent: number): Observable<StudyTopicDto> {
    return this.captureCorrelation(
      this.http.post<StudyTopicDto>(`${this.baseUrl}/study/${id}/logs`, { notes, minutesSpent }, { observe: 'response' })
    );
  }
}
