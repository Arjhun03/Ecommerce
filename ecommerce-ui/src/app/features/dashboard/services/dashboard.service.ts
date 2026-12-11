import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, catchError, finalize, tap, throwError } from 'rxjs';

import { API_BASE_URL } from '../../../core/services/api-config.service';
import { DashboardSummary } from '../models/dashboard.model';

@Injectable({
  providedIn: 'root'
})
export class DashboardService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${API_BASE_URL}/dashboard/summary`;

  private readonly summarySignal = signal<DashboardSummary | null>(null);
  private readonly loadingSignal = signal(false);
  private readonly errorSignal = signal('');
  private readonly lastRefreshedSignal = signal<Date | null>(null);

  readonly summary = this.summarySignal.asReadonly();
  readonly isLoading = this.loadingSignal.asReadonly();
  readonly errorMessage = this.errorSignal.asReadonly();
  readonly lastRefreshed = this.lastRefreshedSignal.asReadonly();

  readonly totalStockAlerts = computed(() => {
    const summary = this.summarySignal();
    return summary ? summary.lowStockCount + summary.outOfStockCount : 0;
  });

  readonly averageOrderValue = computed(() => {
    const summary = this.summarySignal();
    if (!summary) {
      return 0;
    }

    const activeOrders = summary.ordersByStatus
      .filter(item => item.status.toLowerCase() !== 'cancelled')
      .reduce((sum, item) => sum + item.orderCount, 0);

    return activeOrders > 0 ? summary.totalRevenue / activeOrders : 0;
  });

  loadSummary(): Observable<DashboardSummary> {
    this.loadingSignal.set(true);
    this.errorSignal.set('');

    return this.http.get<DashboardSummary>(this.apiUrl).pipe(
      tap(summary => {
        this.summarySignal.set(summary);
        this.lastRefreshedSignal.set(new Date());
      }),
      catchError((error: HttpErrorResponse) => {
        const message =
          (typeof error.error === 'string'
            ? error.error
            : error.error?.message) ||
          'Unable to load dashboard summary.';

        this.errorSignal.set(message);
        return throwError(() => error);
      }),
      finalize(() => this.loadingSignal.set(false))
    );
  }
}
