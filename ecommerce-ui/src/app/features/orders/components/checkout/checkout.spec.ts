import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { CheckoutComponent } from './checkout';
import { API_BASE_URL } from '../../../../core/services/api-config.service';
import { Cart } from '../../../cart/models/cart.model';

describe('CheckoutComponent', () => {
  let component: CheckoutComponent;
  let fixture: ComponentFixture<CheckoutComponent>;
  let httpMock: HttpTestingController;
  let router: Router;

  const cartUrl = `${API_BASE_URL}/cart`;
  const checkoutUrl = `${API_BASE_URL}/orders/checkout`;

  const mockCart: Cart = {
    cartId: 1,
    userId: 5,
    items: [
      {
        cartItemId: 11,
        productId: 1,
        productName: 'Mechanical Keyboard',
        imageUrl: null,
        unitPrice: 2500,
        quantity: 2,
        availableStock: 5,
        subtotal: 5000
      }
    ],
    totalItems: 2,
    totalAmount: 5000,
    updatedAt: '2026-12-10T10:00:00Z'
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CheckoutComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([])
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    fixture = TestBed.createComponent(CheckoutComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
    vi.restoreAllMocks();
  });

  function flushCart(cart = mockCart): void {
    const req = httpMock.expectOne(cartUrl);
    req.flush(cart);
    fixture.detectChanges();
  }

  it('should render cart summary and validate required shipping fields', () => {
    flushCart();

    expect(fixture.nativeElement.textContent).toContain('Mechanical Keyboard');
    expect(fixture.nativeElement.textContent).toContain('5,000.00');

    component.submitOrder();
    fixture.detectChanges();

    expect(component.checkoutForm.invalid).toBe(true);
    expect(component.checkoutForm.controls.shippingFullName.touched).toBe(true);
  });

  it('should dynamically switch validators when payment method changes', () => {
    flushCart();

    // CashOnDelivery disables UPI and Card controls
    expect(component.checkoutForm.controls.upiId.disabled).toBe(true);
    expect(component.cardDetailsGroup.disabled).toBe(true);

    // Switch to UPI
    component.checkoutForm.controls.paymentMethod.setValue('Upi');
    fixture.detectChanges();
    expect(component.checkoutForm.controls.upiId.enabled).toBe(true);
    expect(component.checkoutForm.controls.upiId.hasError('required')).toBe(true);
    expect(component.cardDetailsGroup.disabled).toBe(true);

    component.checkoutForm.controls.upiId.setValue('bad-upi');
    expect(component.checkoutForm.controls.upiId.hasError('invalidUpiId')).toBe(true);

    // Switch to Card
    component.checkoutForm.controls.paymentMethod.setValue('Card');
    fixture.detectChanges();
    expect(component.checkoutForm.controls.upiId.disabled).toBe(true);
    expect(component.cardDetailsGroup.enabled).toBe(true);
    expect(component.cardDetailsGroup.controls.cardNumber.hasError('required')).toBe(true);
  });

  it('should support adding and removing dynamic delivery instructions FormArray controls', () => {
    flushCart();

    expect(component.deliveryInstructions.length).toBe(0);

    component.addInstruction('Leave at door');
    component.addInstruction('   ');
    expect(component.deliveryInstructions.length).toBe(2);
    expect(component.deliveryInstructions.at(1).hasError('whitespace')).toBe(true);

    component.removeInstruction(1);
    expect(component.deliveryInstructions.length).toBe(1);
  });

  it('should submit valid checkout form with card details and navigate to orders', () => {
    flushCart();
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.checkoutForm.patchValue({
      shippingFullName: 'Arjhun Tester',
      shippingAddress: '42 MG Road',
      shippingCity: 'Bengaluru',
      shippingPostalCode: '560001',
      shippingPhone: '9876543210',
      paymentMethod: 'Card'
    });
    component.cardDetailsGroup.setValue({
      cardNumber: '4111 1111 1111 4242',
      cardExpiry: '12/30',
      cardCvv: '123'
    });
    component.addInstruction('Ring bell');

    component.submitOrder();

    const req = httpMock.expectOne(checkoutUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({
      shippingFullName: 'Arjhun Tester',
      shippingAddress: '42 MG Road',
      shippingCity: 'Bengaluru',
      shippingPostalCode: '560001',
      shippingPhone: '9876543210',
      paymentMethod: 'Card',
      upiId: null,
      cardLastFour: '4242',
      simulatePaymentFailure: false,
      deliveryInstructions: ['Ring bell']
    });

    req.flush({
      orderId: 88,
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
      notes: 'Ring bell',
      items: [],
      payment: null
    });

    expect(navigateSpy).toHaveBeenCalledWith(['/orders'], {
      queryParams: { placedOrderId: 88 }
    });
  });

  it('should display error message when checkout API fails', () => {
    flushCart();

    component.checkoutForm.patchValue({
      shippingFullName: 'Arjhun Tester',
      shippingAddress: '42 MG Road',
      shippingCity: 'Bengaluru',
      shippingPostalCode: '560001',
      shippingPhone: '9876543210',
      paymentMethod: 'Upi',
      upiId: 'arjhun@upi'
    });

    component.submitOrder();

    const req = httpMock.expectOne(checkoutUrl);
    req.flush(
      { message: 'Payment authorization failed. Order has been rolled back.' },
      { status: 400, statusText: 'Bad Request' }
    );
    fixture.detectChanges();

    expect(component.isSubmitting()).toBe(false);
    expect(component.errorMessage()).toBe(
      'Payment authorization failed. Order has been rolled back.'
    );
    expect(fixture.nativeElement.textContent).toContain(
      'Payment authorization failed. Order has been rolled back.'
    );
  });
});
