import { Injectable, signal } from '@angular/core';

export interface AppNotification {
  type: 'error' | 'success';
  message: string;
}

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private readonly notificationSignal = signal<AppNotification | null>(null);

  readonly notification = this.notificationSignal.asReadonly();

  showError(message: string): void {
    this.notificationSignal.set({ type: 'error', message });
  }

  showSuccess(message: string): void {
    this.notificationSignal.set({ type: 'success', message });
  }

  dismiss(): void {
    this.notificationSignal.set(null);
  }
}
