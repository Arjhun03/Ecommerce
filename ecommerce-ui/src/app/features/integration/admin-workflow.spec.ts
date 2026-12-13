import { TestBed } from '@angular/core/testing';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { authInterceptor } from '../../core/interceptors/auth.interceptor';
import { errorInterceptor } from '../../core/interceptors/error.interceptor';
import { LoadingService } from '../../core/services/loading.service';
import { NotificationService } from '../../core/services/notification.service';
import { DashboardService } from '../dashboard/services/dashboard.service';
import { InventoryService } from '../inventory/services/inventory.service';
import { OrderService } from '../orders/services/order.service';
import { API_BASE_URL } from '../../core/services/api-config.service';

describe('Admin Operations Workflow Integration', () => {
  let httpMock: HttpTestingController;
  let dashboardService: DashboardService;
  let inventoryService: InventoryService;
  let orderService: OrderService;
  let loadingService: LoadingService;
  let notificationService: NotificationService;

  beforeEach(() => {
    sessionStorage.setItem('ecommerce_access_token', 'test-admin-jwt');

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor, errorInterceptor])),
        provideHttpClientTesting()
      ]
    });

    httpMock = TestBed.inject(HttpTestingController);
    dashboardService = TestBed.inject(DashboardService);
    inventoryService = TestBed.inject(InventoryService);
    orderService = TestBed.inject(OrderService);
    loadingService = TestBed.inject(LoadingService);
    notificationService = TestBed.inject(NotificationService);
  });

  afterEach(() => {
    sessionStorage.clear();
    httpMock.verify();
  });

  it('should integrate dashboard analytics, inventory restock, and order fulfillment with interceptors', () => {
    // 1. Load Dashboard Summary
    dashboardService.loadSummary().subscribe();
    expect(loadingService.isLoading()).toBe(true);

    const dashReq = httpMock.expectOne(`${API_BASE_URL}/dashboard/summary`);
    expect(dashReq.request.headers.get('Authorization')).toBe('Bearer test-admin-jwt');
    dashReq.flush({
      totalProducts: 4,
      activeProducts: 4,
      totalCategories: 2,
      totalCustomers: 6,
      totalOrders: 2,
      totalRevenue: 15000,
      lowStockCount: 1,
      outOfStockCount: 0,
      ordersByStatus: [{ status: 'Confirmed', orderCount: 2, totalAmount: 15000 }],
      categorySales: [],
      topSellingProducts: [],
      lowStockItems: [],
      recentOrders: []
    });

    expect(dashboardService.totalStockAlerts()).toBe(1);
    expect(dashboardService.averageOrderValue()).toBe(7500);
    expect(loadingService.isLoading()).toBe(false);

    // 2. Load Inventory & Restock Low-Stock Product
    inventoryService.loadInventory().subscribe();
    const invReq = httpMock.expectOne(`${API_BASE_URL}/inventory`);
    invReq.flush([
      {
        inventoryId: 1,
        productId: 5,
        productName: 'Mechanical Keyboard',
        categoryId: 1,
        categoryName: 'Accessories',
        price: 3000,
        isProductActive: true,
        stockQuantity: 2,
        reorderLevel: 3,
        isLowStock: true,
        isOutOfStock: false,
        lastUpdated: '2026-12-13T10:00:00Z'
      }
    ]);
    expect(inventoryService.lowStockCount()).toBe(1);

    inventoryService.adjustStock(5, { quantityChange: 10, reason: 'Restock' }).subscribe();
    const adjustReq = httpMock.expectOne(`${API_BASE_URL}/inventory/product/5/adjust`);
    expect(adjustReq.request.headers.get('Authorization')).toBe('Bearer test-admin-jwt');
    adjustReq.flush({
      inventoryId: 1,
      productId: 5,
      productName: 'Mechanical Keyboard',
      categoryId: 1,
      categoryName: 'Accessories',
      price: 3000,
      isProductActive: true,
      stockQuantity: 12,
      reorderLevel: 3,
      isLowStock: false,
      isOutOfStock: false,
      lastUpdated: '2026-12-13T10:05:00Z'
    });
    expect(inventoryService.lowStockCount()).toBe(0);
    expect(inventoryService.totalUnitsInStock()).toBe(12);

    // 3. Ship Order and verify error interceptor on server failure
    orderService.updateOrderStatus(10, 'Shipped').subscribe();
    const shipReq = httpMock.expectOne(`${API_BASE_URL}/orders/10/status`);
    shipReq.flush({
      orderId: 10,
      userId: 2,
      customerName: 'Buyer',
      orderDate: '2026-12-13T09:00:00Z',
      totalAmount: 3000,
      status: 'Shipped',
      shippingFullName: 'Buyer',
      shippingAddress: '123 Street',
      shippingCity: 'Bengaluru',
      shippingPostalCode: '560001',
      shippingPhone: '9876543210',
      notes: null,
      items: [],
      payment: null
    });

    orderService.updateOrderStatus(10, 'Delivered').subscribe({ error: () => {} });
    const errReq = httpMock.expectOne(`${API_BASE_URL}/orders/10/status`);
    errReq.flush(
      { message: 'Database timeout' },
      { status: 500, statusText: 'Internal Server Error' }
    );

    expect(notificationService.notification()).toEqual({
      type: 'error',
      message: 'Database timeout'
    });
    expect(loadingService.isLoading()).toBe(false);
  });
});
