import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { InventoryService } from './inventory.service';
import { API_BASE_URL } from '../../../core/services/api-config.service';
import { InventoryItem } from '../models/inventory.model';

describe('InventoryService', () => {
  let service: InventoryService;
  let httpMock: HttpTestingController;
  const apiUrl = `${API_BASE_URL}/inventory`;

  const mockItems: InventoryItem[] = [
    {
      inventoryId: 1,
      productId: 10,
      productName: 'Gaming Mouse',
      categoryId: 1,
      categoryName: 'Accessories',
      price: 1500,
      isProductActive: true,
      stockQuantity: 2,
      reorderLevel: 3,
      isLowStock: true,
      isOutOfStock: false,
      lastUpdated: '2026-12-11T10:00:00Z'
    },
    {
      inventoryId: 2,
      productId: 11,
      productName: 'USB-C Hub',
      categoryId: 1,
      categoryName: 'Accessories',
      price: 2200,
      isProductActive: true,
      stockQuantity: 0,
      reorderLevel: 2,
      isLowStock: false,
      isOutOfStock: true,
      lastUpdated: '2026-12-11T10:00:00Z'
    },
    {
      inventoryId: 3,
      productId: 12,
      productName: 'Laptop Stand',
      categoryId: 1,
      categoryName: 'Accessories',
      price: 1800,
      isProductActive: true,
      stockQuantity: 15,
      reorderLevel: 3,
      isLowStock: false,
      isOutOfStock: false,
      lastUpdated: '2026-12-11T10:00:00Z'
    }
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });

    service = TestBed.inject(InventoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should load inventory and compute stock summary signals', () => {
    service.loadInventory().subscribe();

    const req = httpMock.expectOne(apiUrl);
    expect(req.request.method).toBe('GET');
    req.flush(mockItems);

    expect(service.items().length).toBe(3);
    expect(service.lowStockCount()).toBe(1);
    expect(service.outOfStockCount()).toBe(1);
    expect(service.totalUnitsInStock()).toBe(17);

    service.setFilter('low');
    expect(service.filteredItems().map(i => i.productId)).toEqual([10]);

    service.setFilter('out');
    expect(service.filteredItems().map(i => i.productId)).toEqual([11]);
  });

  it('should update inventory and refresh shared item signal', () => {
    service.loadInventory().subscribe();
    httpMock.expectOne(apiUrl).flush(mockItems);

    const updatedItem: InventoryItem = {
      ...mockItems[1],
      stockQuantity: 8,
      isOutOfStock: false,
      isLowStock: false
    };

    service
      .updateInventory(11, { stockQuantity: 8, reorderLevel: 2 })
      .subscribe();

    const req = httpMock.expectOne(`${apiUrl}/product/11`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ stockQuantity: 8, reorderLevel: 2 });
    req.flush(updatedItem);

    expect(service.outOfStockCount()).toBe(0);
    expect(service.totalUnitsInStock()).toBe(25);
  });

  it('should adjust stock via PATCH and handle errors', () => {
    service.loadInventory().subscribe();
    httpMock.expectOne(apiUrl).flush(mockItems);

    service
      .adjustStock(10, { quantityChange: 5, reason: 'Restock' })
      .subscribe();

    const patchReq = httpMock.expectOne(`${apiUrl}/product/10/adjust`);
    expect(patchReq.request.method).toBe('PATCH');
    patchReq.flush({ ...mockItems[0], stockQuantity: 7, isLowStock: false });

    expect(service.lowStockCount()).toBe(0);

    service.adjustStock(10, { quantityChange: -99 }).subscribe({
      error: err => expect(err.status).toBe(400)
    });

    const errReq = httpMock.expectOne(`${apiUrl}/product/10/adjust`);
    errReq.flush(
      { message: 'Insufficient stock.' },
      { status: 400, statusText: 'Bad Request' }
    );

    expect(service.errorMessage()).toBe('Insufficient stock.');
  });
});
