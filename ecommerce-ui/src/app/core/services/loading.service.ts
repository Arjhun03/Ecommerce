import { Injectable, computed, signal } from '@angular/core';

@Injectable({
  providedIn: 'root'
})
export class LoadingService {
  private readonly activeRequestsSignal = signal(0);

  readonly activeRequests = this.activeRequestsSignal.asReadonly();
  readonly isLoading = computed(() => this.activeRequestsSignal() > 0);

  start(): void {
    this.activeRequestsSignal.update(count => count + 1);
  }

  stop(): void {
    this.activeRequestsSignal.update(count => Math.max(0, count - 1));
  }

  reset(): void {
    this.activeRequestsSignal.set(0);
  }
}
