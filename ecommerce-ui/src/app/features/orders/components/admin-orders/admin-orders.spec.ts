import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { AdminOrdersComponent } from './admin-orders';
import { API_BASE_URL } from '../../../../core/services/api-config.service';
import { Order } from '../../models/order.model';

describe('AdminOrdersComponent', () => {
  let component: AdminOrdersComponent;
  let fixture: ComponentFixture<AdminOrdersComponent>;
  let httpMock: HttpTestingController;

  const ordersUrl = `${API_BASE_URL}/orders`;

  const mockOrders: Order[] = [
    {
      orderId: 12,
      userId: 5,
      customerName: 'Arjhun',
      orderDate: '2026-12-12T10:00:00Z',
      totalAmount: 2500,
      status: 'Confirmed',
      shippingFullName: 'Arjhun',
      shippingAddress: '42 MG Road',
      shippingCity: 'Bengaluru',
      shippingPostalCode: '560001',
      shippingPhone: '9876543210',
      notes: null,
      items: [],
      payment: {
        paymentId: 1,
        amount: 2500,
        paymentMethod: 'CashOnDelivery',
        paymentStatus: 'Pending',
        transactionReference: 'COD-12-ABC',
        paymentDate: null
      }
    }
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminOrdersComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(AdminOrdersComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should load orders and transition order status', () => {
    httpMock.expectOne(ordersUrl).flush(mockOrders);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('#12');
    expect(fixture.nativeElement.textContent).toContain('Arjhun');
    expect(component.getNextStatuses('Confirmed')).toEqual(['Shipped', 'Cancelled']);

    component.changeStatus(mockOrders[0], 'Shipped');

    const putReq = httpMock.expectOne(`${ordersUrl}/12/status`);
    expect(putReq.request.method).toBe('PUT');
    expect(putReq.request.body).toEqual({ status: 'Shipped' });
    putReq.flush({ ...mockOrders[0], status: 'Shipped' });
    fixture.detectChanges();

    expect(component.orders()[0].status).toBe('Shipped');
  });

  it('should display error message when status update fails', () => {
    httpMock.expectOne(ordersUrl).flush(mockOrders);
    fixture.detectChanges();

    component.changeStatus(mockOrders[0], 'Delivered');

    const putReq = httpMock.expectOne(`${ordersUrl}/12/status`);
    putReq.flush(
      { message: 'Invalid status transition.' },
      { status: 400, statusText: 'Bad Request' }
    );
    fixture.detectChanges();

    expect(component.errorMessage()).toBe('Invalid status transition.');
  });
});
