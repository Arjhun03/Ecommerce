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
import { ProductService } from '../products/services/product.service';
import { CartService } from '../cart/services/cart.service';
import { OrderService } from '../orders/services/order.service';
import { API_BASE_URL } from '../../core/services/api-config.service';

describe('Customer Shopping Workflow Integration', () => {
  let httpMock: HttpTestingController;
  let productService: ProductService;
  let cartService: CartService;
  let orderService: OrderService;
  let loadingService: LoadingService;

  beforeEach(() => {
    sessionStorage.setItem('ecommerce_access_token', 'test-customer-jwt');

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor, errorInterceptor])),
        provideHttpClientTesting()
      ]
    });

    httpMock = TestBed.inject(HttpTestingController);
    productService = TestBed.inject(ProductService);
    cartService = TestBed.inject(CartService);
    orderService = TestBed.inject(OrderService);
    loadingService = TestBed.inject(LoadingService);
  });

  afterEach(() => {
    sessionStorage.clear();
    httpMock.verify();
  });

  it('should execute search -> add to cart -> checkout -> clear cart with auth & loading interceptors', () => {
    // 1. Search products
    let foundProductId = 0;
    productService
      .searchProducts({ search: 'mouse', pageNumber: 1, pageSize: 8 })
      .subscribe(res => {
        foundProductId = res.items[0].productId;
      });

    expect(loadingService.isLoading()).toBe(true);
    const searchReq = httpMock.expectOne(
      req =>
        req.url === `${API_BASE_URL}/products` &&
        req.params.get('search') === 'mouse'
    );
    expect(searchReq.request.headers.get('Authorization')).toBe(
      'Bearer test-customer-jwt'
    );
    searchReq.flush({
      items: [
        {
          productId: 9,
          categoryId: 1,
          productName: 'Wireless Mouse',
          description: 'Ergonomic',
          price: 1500,
          imageUrl: null,
          isActive: true,
          categoryName: 'Accessories',
          stockQuantity: 4,
          isInStock: true
        }
      ],
      pageNumber: 1,
      pageSize: 8,
      totalRecords: 1,
      totalPages: 1
    });
    expect(foundProductId).toBe(9);
    expect(loadingService.isLoading()).toBe(false);

    // 2. Add product to cart
    cartService.addItem(foundProductId, 2).subscribe();
    const cartReq = httpMock.expectOne(`${API_BASE_URL}/cart/items`);
    expect(cartReq.request.headers.get('Authorization')).toBe(
      'Bearer test-customer-jwt'
    );
    cartReq.flush({
      cartId: 1,
      userId: 3,
      items: [
        {
          cartItemId: 50,
          productId: 9,
          productName: 'Wireless Mouse',
          imageUrl: null,
          unitPrice: 1500,
          quantity: 2,
          availableStock: 4,
          subtotal: 3000
        }
      ],
      totalItems: 2,
      totalAmount: 3000,
      updatedAt: '2026-12-12T10:00:00Z'
    });
    expect(cartService.currentCart.totalAmount).toBe(3000);

    // 3. Checkout clears shared CartService state
    let placedOrderId = 0;
    orderService
      .checkout({
        shippingFullName: 'Buyer',
        shippingAddress: '42 MG Road',
        shippingCity: 'Bengaluru',
        shippingPostalCode: '560001',
        shippingPhone: '9876543210',
        paymentMethod: 'Upi',
        upiId: 'buyer@upi'
      })
      .subscribe(order => {
        placedOrderId = order.orderId;
      });

    const checkoutReq = httpMock.expectOne(`${API_BASE_URL}/orders/checkout`);
    expect(checkoutReq.request.headers.get('Authorization')).toBe(
      'Bearer test-customer-jwt'
    );
    checkoutReq.flush({
      orderId: 77,
      userId: 3,
      customerName: 'Buyer',
      orderDate: '2026-12-12T10:05:00Z',
      totalAmount: 3000,
      status: 'Confirmed',
      shippingFullName: 'Buyer',
      shippingAddress: '42 MG Road',
      shippingCity: 'Bengaluru',
      shippingPostalCode: '560001',
      shippingPhone: '9876543210',
      notes: null,
      items: [],
      payment: null
    });

    expect(placedOrderId).toBe(77);
    expect(cartService.currentCart.items).toEqual([]);
    expect(cartService.currentCart.totalItems).toBe(0);
    expect(loadingService.isLoading()).toBe(false);
  });
});
