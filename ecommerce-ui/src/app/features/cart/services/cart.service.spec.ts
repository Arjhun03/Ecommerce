import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { CartService } from './cart.service';
import { API_BASE_URL } from '../../../core/services/api-config.service';
import { Cart } from '../models/cart.model';

describe('CartService', () => {
  let service: CartService;
  let httpMock: HttpTestingController;
  const cartUrl = `${API_BASE_URL}/cart`;

  const mockCart: Cart = {
    cartId: 10,
    userId: 2,
    items: [
      {
        cartItemId: 101,
        productId: 1,
        productName: 'Wireless Mouse',
        imageUrl: null,
        unitPrice: 1500,
        quantity: 2,
        availableStock: 8,
        subtotal: 3000
      }
    ],
    totalItems: 2,
    totalAmount: 3000,
    updatedAt: '2026-12-09T10:00:00Z'
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });

    service = TestBed.inject(CartService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should load cart and update shared BehaviorSubject streams', () => {
    let itemCount = 0;
    let total = 0;
    service.cartItemCount$.subscribe(count => (itemCount = count));
    service.cartTotal$.subscribe(amount => (total = amount));

    service.loadCart().subscribe(cart => {
      expect(cart).toEqual(mockCart);
    });

    const req = httpMock.expectOne(cartUrl);
    expect(req.request.method).toBe('GET');
    req.flush(mockCart);

    expect(service.currentCart).toEqual(mockCart);
    expect(itemCount).toBe(2);
    expect(total).toBe(3000);
  });

  it('should add item to cart via POST', () => {
    service.addItem(1, 2).subscribe(cart => {
      expect(cart.totalItems).toBe(2);
    });

    const req = httpMock.expectOne(`${cartUrl}/items`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ productId: 1, quantity: 2 });
    req.flush(mockCart);
  });

  it('should update item quantity via PUT', () => {
    const updatedCart: Cart = {
      ...mockCart,
      items: [{ ...mockCart.items[0], quantity: 3, subtotal: 4500 }],
      totalItems: 3,
      totalAmount: 4500
    };

    service.updateItemQuantity(101, 3).subscribe(cart => {
      expect(cart.totalAmount).toBe(4500);
    });

    const req = httpMock.expectOne(`${cartUrl}/items/101`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ quantity: 3 });
    req.flush(updatedCart);

    expect(service.currentCart.totalItems).toBe(3);
  });

  it('should remove item via DELETE', () => {
    const emptyCart: Cart = {
      ...mockCart,
      items: [],
      totalItems: 0,
      totalAmount: 0
    };

    service.removeItem(101).subscribe(cart => {
      expect(cart.items.length).toBe(0);
    });

    const req = httpMock.expectOne(`${cartUrl}/items/101`);
    expect(req.request.method).toBe('DELETE');
    req.flush(emptyCart);

    expect(service.currentCart.totalItems).toBe(0);
  });

  it('should capture server error message on failure', () => {
    let errorMessage = '';
    service.error$.subscribe(msg => (errorMessage = msg));

    service.addItem(1, 99).subscribe({
      error: err => {
        expect(err.status).toBe(400);
      }
    });

    const req = httpMock.expectOne(`${cartUrl}/items`);
    req.flush(
      { message: 'Only 8 unit(s) available in stock.' },
      { status: 400, statusText: 'Bad Request' }
    );

    expect(errorMessage).toBe('Only 8 unit(s) available in stock.');
  });

  it('should reset local cart state on clearLocalCart', () => {
    service.loadCart().subscribe();
    httpMock.expectOne(cartUrl).flush(mockCart);

    service.clearLocalCart();

    expect(service.currentCart.items).toEqual([]);
    expect(service.currentCart.totalItems).toBe(0);
    expect(service.currentCart.totalAmount).toBe(0);
  });
});
