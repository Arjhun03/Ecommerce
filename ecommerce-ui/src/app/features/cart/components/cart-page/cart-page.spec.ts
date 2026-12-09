import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { CartPage } from './cart-page';
import { API_BASE_URL } from '../../../../core/services/api-config.service';
import { Cart } from '../../models/cart.model';

describe('CartPage', () => {
  let component: CartPage;
  let fixture: ComponentFixture<CartPage>;
  let httpMock: HttpTestingController;

  const cartUrl = `${API_BASE_URL}/cart`;

  const mockCart: Cart = {
    cartId: 1,
    userId: 5,
    items: [
      {
        cartItemId: 11,
        productId: 1,
        productName: 'Mechanical Keyboard',
        imageUrl: null,
        unitPrice: 2000,
        quantity: 2,
        availableStock: 3,
        subtotal: 4000
      }
    ],
    totalItems: 2,
    totalAmount: 4000,
    updatedAt: '2026-12-09T10:00:00Z'
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CartPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([])
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CartPage);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should show loading state and then render cart items and totals', () => {
    expect(fixture.nativeElement.textContent).toContain(
      'Loading your shopping cart...'
    );

    const req = httpMock.expectOne(cartUrl);
    req.flush(mockCart);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Mechanical Keyboard');
    expect(text).toContain('4,000.00');
    expect(text).toContain('Total Items');
  });

  it('should display empty cart message when cart has no items', () => {
    const req = httpMock.expectOne(cartUrl);
    req.flush({
      cartId: 1,
      userId: 5,
      items: [],
      totalItems: 0,
      totalAmount: 0,
      updatedAt: '2026-12-09T10:00:00Z'
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Your shopping cart is empty.'
    );
  });

  it('should increase and decrease item quantity and update totals', () => {
    httpMock.expectOne(cartUrl).flush(mockCart);
    fixture.detectChanges();

    component.increaseQuantity(mockCart.items[0]);
    const incReq = httpMock.expectOne(`${cartUrl}/items/11`);
    expect(incReq.request.method).toBe('PUT');
    expect(incReq.request.body).toEqual({ quantity: 3 });

    const updatedCart: Cart = {
      ...mockCart,
      items: [{ ...mockCart.items[0], quantity: 3, subtotal: 6000 }],
      totalItems: 3,
      totalAmount: 6000
    };
    incReq.flush(updatedCart);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('6,000.00');

    component.decreaseQuantity(updatedCart.items[0]);
    const decReq = httpMock.expectOne(`${cartUrl}/items/11`);
    expect(decReq.request.body).toEqual({ quantity: 2 });
    decReq.flush(mockCart);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('4,000.00');
  });

  it('should remove item from cart and show empty message', () => {
    httpMock.expectOne(cartUrl).flush(mockCart);
    fixture.detectChanges();

    component.removeItem(mockCart.items[0]);
    const delReq = httpMock.expectOne(`${cartUrl}/items/11`);
    expect(delReq.request.method).toBe('DELETE');
    delReq.flush({
      cartId: 1,
      userId: 5,
      items: [],
      totalItems: 0,
      totalAmount: 0,
      updatedAt: '2026-12-09T10:00:00Z'
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Your shopping cart is empty.'
    );
  });

  it('should display error banner when loading cart fails', () => {
    const req = httpMock.expectOne(cartUrl);
    req.flush(
      { message: 'Unable to load shopping cart.' },
      { status: 500, statusText: 'Internal Server Error' }
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Unable to load shopping cart.'
    );
  });
});
