import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { InventoryManagementComponent } from './inventory-management';
import { API_BASE_URL } from '../../../../core/services/api-config.service';
import { InventoryItem } from '../../models/inventory.model';

describe('InventoryManagementComponent', () => {
  let component: InventoryManagementComponent;
  let fixture: ComponentFixture<InventoryManagementComponent>;
  let httpMock: HttpTestingController;
  const inventoryUrl = `${API_BASE_URL}/inventory`;

  const mockItems: InventoryItem[] = [
    {
      inventoryId: 1,
      productId: 1,
      productName: 'MacBook Air',
      categoryId: 1,
      categoryName: 'Laptops',
      price: 99999,
      isProductActive: true,
      stockQuantity: 2,
      reorderLevel: 3,
      isLowStock: true,
      isOutOfStock: false,
      lastUpdated: '2026-12-11T10:00:00Z'
    },
    {
      inventoryId: 2,
      productId: 2,
      productName: 'Wireless Mouse',
      categoryId: 2,
      categoryName: 'Accessories',
      price: 1500,
      isProductActive: true,
      stockQuantity: 10,
      reorderLevel: 2,
      isLowStock: false,
      isOutOfStock: false,
      lastUpdated: '2026-12-11T10:00:00Z'
    }
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InventoryManagementComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InventoryManagementComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should load inventory items and filter with signals', () => {
    httpMock.expectOne(inventoryUrl).flush(mockItems);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('MacBook Air');
    expect(fixture.nativeElement.textContent).toContain('Wireless Mouse');
    expect(component.totalUnitsInStock()).toBe(12);

    component.setFilter('low');
    fixture.detectChanges();
    expect(component.visibleItems().length).toBe(1);
    expect(component.visibleItems()[0].productName).toBe('MacBook Air');

    component.setFilter('all');
    component.onSearchChange('mouse');
    fixture.detectChanges();
    expect(component.visibleItems().length).toBe(1);
    expect(component.visibleItems()[0].productName).toBe('Wireless Mouse');
  });

  it('should adjust stock quantity and update UI', () => {
    httpMock.expectOne(inventoryUrl).flush(mockItems);
    fixture.detectChanges();

    component.adjustStock(mockItems[0], 5);

    const req = httpMock.expectOne(`${inventoryUrl}/product/1/adjust`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({
      quantityChange: 5,
      reason: 'Manual restock'
    });
    req.flush({ ...mockItems[0], stockQuantity: 7, isLowStock: false });
    fixture.detectChanges();

    expect(component.statusFeedback()).toContain('Updated "MacBook Air" stock to 7.');
    expect(component.totalUnitsInStock()).toBe(17);
  });

  it('should save inline stock and reorder level edits', () => {
    httpMock.expectOne(inventoryUrl).flush(mockItems);
    fixture.detectChanges();

    component.startEdit(mockItems[1]);
    component.editStockInput.set(25);
    component.editReorderInput.set(5);
    component.saveEdit(mockItems[1]);

    const req = httpMock.expectOne(`${inventoryUrl}/product/2`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ stockQuantity: 25, reorderLevel: 5 });
    req.flush({ ...mockItems[1], stockQuantity: 25, reorderLevel: 5 });
    fixture.detectChanges();

    expect(component.editingProductId()).toBeNull();
    expect(component.statusFeedback()).toContain('Saved "Wireless Mouse"');
  });
});
