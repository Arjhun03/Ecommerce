import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { OrderService } from './order.service';
import { CartService } from '../../cart/services/cart.service';
import { API_BASE_URL } from '../../../core/services/api-config.service';
import { CheckoutRequest, Order } from '../models/order.model';

describe('OrderService', () => {
  let service: OrderService;
  let cartService: CartService;
  let httpMock: HttpTestingController;
  const ordersUrl = `${API_BASE_URL}/orders`;

  const mockOrder: Order = {
    orderId: 101,
    userId: 5,
    customerName: 'Arjhun',
    orderDate: '2026-12-10T10:00:00Z',
    totalAmount: 3000,
    status: 'Confirmed',
    shippingFullName: 'Arjhun',
    shippingAddress: '42 MG Road',
    shippingCity: 'Bengaluru',
    shippingPostalCode: '560001',
    shippingPhone: '9876543210',
    notes: 'Call on arrival',
    items: [
      {
        orderItemId: 1,
        productId: 1,
        productName: 'Wireless Mouse',
        imageUrl: null,
        quantity: 2,
        unitPrice: 1500,
        subtotal: 3000
      }
    ],
    payment: {
      paymentId: 1,
      amount: 3000,
      paymentMethod: 'Upi',
      paymentStatus: 'Successful',
      transactionReference: 'UPI-101-ABC',
      paymentDate: '2026-12-10T10:00:00Z'
    }
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });

    service = TestBed.inject(OrderService);
    cartService = TestBed.inject(CartService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    vi.restoreAllMocks();
  });

  it('should submit checkout and clear local cart state', () => {
    const clearSpy = vi.spyOn(cartService, 'clearLocalCart');
    const request: CheckoutRequest = {
      shippingFullName: 'Arjhun',
      shippingAddress: '42 MG Road',
      shippingCity: 'Bengaluru',
      shippingPostalCode: '560001',
      shippingPhone: '9876543210',
      paymentMethod: 'Upi',
      upiId: 'arjhun@upi'
    };

    service.checkout(request).subscribe(order => {
      expect(order.orderId).toBe(101);
      expect(order.status).toBe('Confirmed');
    });

    const req = httpMock.expectOne(`${ordersUrl}/checkout`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush(mockOrder);

    expect(clearSpy).toHaveBeenCalledOnce();
  });

  it('should fetch current customer orders', () => {
    service.getMyOrders().subscribe(orders => {
      expect(orders.length).toBe(1);
      expect(orders[0].orderId).toBe(101);
    });

    const req = httpMock.expectOne(`${ordersUrl}/my`);
    expect(req.request.method).toBe('GET');
    req.flush([mockOrder]);
  });

  it('should cancel an order', () => {
    service.cancelOrder(101).subscribe(order => {
      expect(order.status).toBe('Cancelled');
    });

    const req = httpMock.expectOne(`${ordersUrl}/101/cancel`);
    expect(req.request.method).toBe('POST');
    req.flush({ ...mockOrder, status: 'Cancelled' });
  });

  it('should update order status for admin', () => {
    service.updateOrderStatus(101, 'Shipped').subscribe(order => {
      expect(order.status).toBe('Shipped');
    });

    const req = httpMock.expectOne(`${ordersUrl}/101/status`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ status: 'Shipped' });
    req.flush({ ...mockOrder, status: 'Shipped' });
  });
});
