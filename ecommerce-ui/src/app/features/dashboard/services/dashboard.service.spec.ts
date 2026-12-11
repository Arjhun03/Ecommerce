import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { DashboardService } from './dashboard.service';
import { API_BASE_URL } from '../../../core/services/api-config.service';
import { DashboardSummary } from '../models/dashboard.model';

describe('DashboardService', () => {
  let service: DashboardService;
  let httpMock: HttpTestingController;
  const summaryUrl = `${API_BASE_URL}/dashboard/summary`;

  const mockSummary: DashboardSummary = {
    totalProducts: 12,
    activeProducts: 9,
    totalCategories: 3,
    totalCustomers: 18,
    totalOrders: 5,
    totalRevenue: 40000,
    lowStockCount: 2,
    outOfStockCount: 1,
    ordersByStatus: [
      { status: 'Confirmed', orderCount: 2, totalAmount: 20000 },
      { status: 'Delivered', orderCount: 2, totalAmount: 20000 },
      { status: 'Cancelled', orderCount: 1, totalAmount: 5000 }
    ],
    categorySales: [
      { categoryId: 1, categoryName: 'Electronics', unitsSold: 4, totalRevenue: 40000 }
    ],
    topSellingProducts: [
      { productId: 1, productName: 'Laptop', unitsSold: 2, totalRevenue: 30000 }
    ],
    lowStockItems: [],
    recentOrders: []
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });

    service = TestBed.inject(DashboardService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should load dashboard summary and compute derived KPI signals', () => {
    service.loadSummary().subscribe(data => {
      expect(data.totalRevenue).toBe(40000);
    });

    const req = httpMock.expectOne(summaryUrl);
    expect(req.request.method).toBe('GET');
    req.flush(mockSummary);

    expect(service.summary()).toEqual(mockSummary);
    expect(service.totalStockAlerts()).toBe(3);
    // 40000 / 4 non-cancelled orders = 10000
    expect(service.averageOrderValue()).toBe(10000);
    expect(service.lastRefreshed()).not.toBeNull();
    expect(service.isLoading()).toBe(false);
  });

  it('should capture error message when summary request fails', () => {
    service.loadSummary().subscribe({
      error: err => expect(err.status).toBe(500)
    });

    const req = httpMock.expectOne(summaryUrl);
    req.flush(
      { message: 'Database unavailable' },
      { status: 500, statusText: 'Internal Server Error' }
    );

    expect(service.errorMessage()).toBe('Database unavailable');
    expect(service.isLoading()).toBe(false);
  });
});
