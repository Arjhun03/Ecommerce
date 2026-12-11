import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Observable, catchError, finalize, tap, throwError } from 'rxjs';

import { API_BASE_URL } from '../../../core/services/api-config.service';
import {
  AdjustStockRequest,
  InventoryItem,
  UpdateInventoryRequest
} from '../models/inventory.model';

export type InventoryFilter = 'all' | 'low' | 'out';

@Injectable({
  providedIn: 'root'
})
export class InventoryService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${API_BASE_URL}/inventory`;

  private readonly itemsSignal = signal<InventoryItem[]>([]);
  private readonly loadingSignal = signal(false);
  private readonly errorSignal = signal('');
  private readonly filterSignal = signal<InventoryFilter>('all');

  readonly items = this.itemsSignal.asReadonly();
  readonly isLoading = this.loadingSignal.asReadonly();
  readonly errorMessage = this.errorSignal.asReadonly();
  readonly filter = this.filterSignal.asReadonly();

  readonly lowStockCount = computed(
    () => this.itemsSignal().filter(item => item.isLowStock).length
  );

  readonly outOfStockCount = computed(
    () => this.itemsSignal().filter(item => item.isOutOfStock).length
  );

  readonly totalUnitsInStock = computed(() =>
    this.itemsSignal().reduce((total, item) => total + item.stockQuantity, 0)
  );

  readonly filteredItems = computed(() => {
    const currentFilter = this.filterSignal();
    const list = this.itemsSignal();

    if (currentFilter === 'low') {
      return list.filter(item => item.isLowStock);
    }

    if (currentFilter === 'out') {
      return list.filter(item => item.isOutOfStock);
    }

    return list;
  });

  setFilter(filter: InventoryFilter): void {
    this.filterSignal.set(filter);
  }

  loadInventory(lowStockOnly = false): Observable<InventoryItem[]> {
    this.loadingSignal.set(true);
    this.errorSignal.set('');

    let params = new HttpParams();
    if (lowStockOnly) {
      params = params.set('lowStockOnly', 'true');
    }

    return this.http.get<InventoryItem[]>(this.apiUrl, { params }).pipe(
      tap(items => this.itemsSignal.set(items)),
      catchError((error: HttpErrorResponse) =>
        this.handleError(error, 'Unable to load inventory records.')
      ),
      finalize(() => this.loadingSignal.set(false))
    );
  }

  updateInventory(
    productId: number,
    request: UpdateInventoryRequest
  ): Observable<InventoryItem> {
    this.errorSignal.set('');

    return this.http
      .put<InventoryItem>(`${this.apiUrl}/product/${productId}`, request)
      .pipe(
        tap(updated => this.upsertItem(updated)),
        catchError((error: HttpErrorResponse) =>
          this.handleError(error, 'Unable to update inventory.')
        )
      );
  }

  adjustStock(
    productId: number,
    request: AdjustStockRequest
  ): Observable<InventoryItem> {
    this.errorSignal.set('');

    return this.http
      .patch<InventoryItem>(
        `${this.apiUrl}/product/${productId}/adjust`,
        request
      )
      .pipe(
        tap(updated => this.upsertItem(updated)),
        catchError((error: HttpErrorResponse) =>
          this.handleError(error, 'Unable to adjust stock quantity.')
        )
      );
  }

  clearError(): void {
    this.errorSignal.set('');
  }

  private upsertItem(updated: InventoryItem): void {
    this.itemsSignal.update(items => {
      const exists = items.some(item => item.productId === updated.productId);
      if (!exists) {
        return [...items, updated];
      }

      return items.map(item =>
        item.productId === updated.productId ? updated : item
      );
    });
  }

  private handleError(
    error: HttpErrorResponse,
    fallbackMessage: string
  ): Observable<never> {
    const message =
      (typeof error.error === 'string' ? error.error : error.error?.message) ||
      fallbackMessage;

    this.errorSignal.set(message);
    return throwError(() => error);
  }
}
