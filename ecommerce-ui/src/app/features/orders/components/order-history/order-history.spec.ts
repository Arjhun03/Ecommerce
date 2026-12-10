import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { OrderHistoryComponent } from './order-history';
import { API_BASE_URL } from '../../../../core/services/api-config.service';
import { Order } from '../../models/order.model';

describe('OrderHistoryComponent', () => {
  let component: OrderHistoryComponent;
  let fixture: ComponentFixture<OrderHistoryComponent>;
  let httpMock: HttpTestingController;

  const ordersUrl = `${API_BASE_URL}/orders`;

  const mockOrders: Order[] = [
    {
      orderId: 25,
      userId: 5,
      customerName: 'Arjhun Tester',
      orderDate: '2026-12-10T10:00:00Z',
      totalAmount: 5000,
      status: 'Confirmed',
      shippingFullName: 'Arjhun Tester',
      shippingAddress: '42 MG Road',
      shippingCity: 'Bengaluru',
      shippingPostalCode: '560001',
      shippingPhone: '9876543210',
      notes: 'Leave at reception',
      items: [
        {
          orderItemId: 1,
          productId: 1,
          productName: 'Mechanical Keyboard',
          imageUrl: null,
          quantity: 2,
          unitPrice: 2500,
          subtotal: 5000
        }
      ],
      payment: {
        paymentId: 10,
        amount: 5000,
        paymentMethod: 'Upi',
        paymentStatus: 'Successful',
        transactionReference: 'UPI-25-XYZ',
        paymentDate: '2026-12-10T10:00:00Z'
      }
    }
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OrderHistoryComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([])
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(OrderHistoryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should load and display customer orders', () => {
    const req = httpMock.expectOne(`${ordersUrl}/my`);
    req.flush(mockOrders);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Order #25');
    expect(text).toContain('Mechanical Keyboard');
    expect(text).toContain('UPI-25-XYZ');
    expect(text).toContain('Confirmed');
  });

  it('should cancel a confirmed order and update UI', () => {
    httpMock.expectOne(`${ordersUrl}/my`).flush(mockOrders);
    fixture.detectChanges();

    component.cancelOrder(mockOrders[0]);

    const cancelReq = httpMock.expectOne(`${ordersUrl}/25/cancel`);
    expect(cancelReq.request.method).toBe('POST');
    cancelReq.flush({
      ...mockOrders[0],
      status: 'Cancelled',
      payment: { ...mockOrders[0].payment!, paymentStatus: 'Refunded' }
    });
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Cancelled');
    expect(text).toContain('Refunded');
  });

  it('should show error message when loading orders fails', () => {
    const req = httpMock.expectOne(`${ordersUrl}/my`);
    req.flush(
      { message: 'Server error' },
      { status: 500, statusText: 'Internal Server Error' }
    );
    fixture.detectChanges();

    expect(component.errorMessage()).toBe('Server error');
    expect(fixture.nativeElement.textContent).toContain('Server error');
  });
});
