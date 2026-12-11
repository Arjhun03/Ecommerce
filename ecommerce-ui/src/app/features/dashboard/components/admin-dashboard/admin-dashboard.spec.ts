import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { AdminDashboardComponent } from './admin-dashboard';
import { API_BASE_URL } from '../../../../core/services/api-config.service';
import { DashboardSummary } from '../../models/dashboard.model';

describe('AdminDashboardComponent', () => {
  let component: AdminDashboardComponent;
  let fixture: ComponentFixture<AdminDashboardComponent>;
  let httpMock: HttpTestingController;
  const summaryUrl = `${API_BASE_URL}/dashboard/summary`;

  const mockSummary: DashboardSummary = {
    totalProducts: 10,
    activeProducts: 8,
    totalCategories: 3,
    totalCustomers: 12,
    totalOrders: 4,
    totalRevenue: 75000,
    lowStockCount: 1,
    outOfStockCount: 1,
    ordersByStatus: [
      { status: 'Confirmed', orderCount: 3, totalAmount: 60000 },
      { status: 'Delivered', orderCount: 1, totalAmount: 15000 }
    ],
    categorySales: [
      { categoryId: 1, categoryName: 'Electronics', unitsSold: 5, totalRevenue: 75000 }
    ],
    topSellingProducts: [
      { productId: 1, productName: 'MacBook Air', unitsSold: 2, totalRevenue: 65000 }
    ],
    lowStockItems: [
      {
        inventoryId: 1,
        productId: 2,
        productName: 'USB Hub',
        categoryId: 1,
        categoryName: 'Electronics',
        price: 1200,
        isProductActive: true,
        stockQuantity: 0,
        reorderLevel: 2,
        isLowStock: false,
        isOutOfStock: true,
        lastUpdated: '2026-12-11T10:00:00Z'
      }
    ],
    recentOrders: [
      {
        orderId: 44,
        customerName: 'Arjhun',
        orderDate: '2026-12-11T10:00:00Z',
        totalAmount: 15000,
        status: 'Delivered'
      }
    ]
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminDashboardComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([])
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(AdminDashboardComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should load dashboard metrics, trigger effect alert, and compute ratios', () => {
    expect(fixture.nativeElement.textContent).toContain(
      'Loading dashboard analytics...'
    );

    const req = httpMock.expectOne(summaryUrl);
    req.flush(mockSummary);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('75,000.00');
    expect(text).toContain('MacBook Air');
    expect(text).toContain('USB Hub');
    expect(text).toContain('#44');
    expect(component.activeProductRatio()).toBe(80);
    expect(component.hasLowStockAlerts()).toBe(true);
    expect(component.alertStatusMessage()).toBe(
      '2 product(s) require inventory attention.'
    );
  });

  it('should refresh summary when refresh button is clicked', () => {
    httpMock.expectOne(summaryUrl).flush(mockSummary);
    fixture.detectChanges();

    component.refreshDashboard();
    const refreshReq = httpMock.expectOne(summaryUrl);
    refreshReq.flush({ ...mockSummary, lowStockCount: 0, outOfStockCount: 0 });
    fixture.detectChanges();

    expect(component.hasLowStockAlerts()).toBe(false);
    expect(component.alertStatusMessage()).toBe(
      'All inventory stock levels are healthy.'
    );
  });

  it('should display error banner when loading dashboard fails', () => {
    const req = httpMock.expectOne(summaryUrl);
    req.flush(
      { message: 'Failed to aggregate data' },
      { status: 500, statusText: 'Internal Server Error' }
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Failed to aggregate data'
    );
  });
});
