import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  FormArray,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { AuthService } from '../../../../core/services/auth.service';
import { CartService } from '../../../cart/services/cart.service';
import { OrderService } from '../../services/order.service';
import { CheckoutRequest, PaymentMethod } from '../../models/order.model';
import {
  cardCvvValidator,
  cardExpiryValidator,
  cardNumberValidator,
  noWhitespaceValidator,
  phoneValidator,
  postalCodeValidator,
  upiIdValidator
} from '../../validators/checkout.validators';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './checkout.html',
  styleUrl: './checkout.scss'
})
export class CheckoutComponent implements OnInit {
  private readonly cartService = inject(CartService);
  private readonly orderService = inject(OrderService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly cart$ = this.cartService.cart$;
  readonly cartLoading$ = this.cartService.loading$;

  isSubmitting = signal(false);
  errorMessage = signal('');

  readonly cardDetailsGroup = new FormGroup({
    cardNumber: new FormControl('', { nonNullable: true }),
    cardExpiry: new FormControl('', { nonNullable: true }),
    cardCvv: new FormControl('', { nonNullable: true })
  });

  readonly checkoutForm = new FormGroup({
    shippingFullName: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.minLength(2),
        Validators.maxLength(100),
        noWhitespaceValidator()
      ]
    }),
    shippingAddress: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.minLength(5),
        Validators.maxLength(250),
        noWhitespaceValidator()
      ]
    }),
    shippingCity: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.minLength(2),
        Validators.maxLength(100),
        noWhitespaceValidator()
      ]
    }),
    shippingPostalCode: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, postalCodeValidator()]
    }),
    shippingPhone: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, phoneValidator()]
    }),
    paymentMethod: new FormControl<PaymentMethod>('CashOnDelivery', {
      nonNullable: true,
      validators: [Validators.required]
    }),
    upiId: new FormControl('', { nonNullable: true }),
    cardDetails: this.cardDetailsGroup,
    simulatePaymentFailure: new FormControl(false, { nonNullable: true }),
    deliveryInstructions: new FormArray<FormControl<string>>([])
  });

  get deliveryInstructions(): FormArray<FormControl<string>> {
    return this.checkoutForm.controls.deliveryInstructions;
  }

  get selectedPaymentMethod(): PaymentMethod {
    return this.checkoutForm.controls.paymentMethod.value;
  }

  ngOnInit(): void {
    const user = this.authService.currentUser;
    if (user?.fullName && !this.checkoutForm.controls.shippingFullName.value) {
      this.checkoutForm.controls.shippingFullName.setValue(user.fullName);
    }

    this.applyDynamicPaymentValidators(this.selectedPaymentMethod);

    this.checkoutForm.controls.paymentMethod.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(method => this.applyDynamicPaymentValidators(method));

    this.cartService.loadCart().subscribe({
      error: () => {
        // Error surfaced in cart stream or empty state
      }
    });
  }

  addInstruction(initialValue = ''): void {
    this.deliveryInstructions.push(
      new FormControl(initialValue, {
        nonNullable: true,
        validators: [
          Validators.required,
          Validators.maxLength(120),
          noWhitespaceValidator()
        ]
      })
    );
  }

  removeInstruction(index: number): void {
    if (index >= 0 && index < this.deliveryInstructions.length) {
      this.deliveryInstructions.removeAt(index);
    }
  }

  submitOrder(): void {
    this.errorMessage.set('');

    if (this.checkoutForm.invalid) {
      this.checkoutForm.markAllAsTouched();
      return;
    }

    if (this.cartService.currentCart.items.length === 0) {
      this.errorMessage.set('Your shopping cart is empty.');
      return;
    }

    const formValue = this.checkoutForm.getRawValue();
    const cleanedCardNumber = formValue.cardDetails.cardNumber.replace(/[\s-]/g, '');

    const request: CheckoutRequest = {
      shippingFullName: formValue.shippingFullName.trim(),
      shippingAddress: formValue.shippingAddress.trim(),
      shippingCity: formValue.shippingCity.trim(),
      shippingPostalCode: formValue.shippingPostalCode.trim(),
      shippingPhone: formValue.shippingPhone.trim(),
      paymentMethod: formValue.paymentMethod,
      upiId: formValue.paymentMethod === 'Upi' ? formValue.upiId.trim() : null,
      cardLastFour:
        formValue.paymentMethod === 'Card' ? cleanedCardNumber.slice(-4) : null,
      simulatePaymentFailure: formValue.simulatePaymentFailure,
      deliveryInstructions: formValue.deliveryInstructions
        .map(item => item.trim())
        .filter(item => item.length > 0)
    };

    this.isSubmitting.set(true);

    this.orderService.checkout(request).subscribe({
      next: order => {
        this.isSubmitting.set(false);
        void this.router.navigate(['/orders'], {
          queryParams: { placedOrderId: order.orderId }
        });
      },
      error: error => {
        this.isSubmitting.set(false);
        this.errorMessage.set(
          error.error?.message || 'Unable to place order. Please review your details and try again.'
        );
      }
    });
  }

  private applyDynamicPaymentValidators(method: PaymentMethod): void {
    const upiControl = this.checkoutForm.controls.upiId;
    const cardNumberControl = this.cardDetailsGroup.controls.cardNumber;
    const cardExpiryControl = this.cardDetailsGroup.controls.cardExpiry;
    const cardCvvControl = this.cardDetailsGroup.controls.cardCvv;

    upiControl.clearValidators();
    cardNumberControl.clearValidators();
    cardExpiryControl.clearValidators();
    cardCvvControl.clearValidators();

    if (method === 'Upi') {
      upiControl.enable({ emitEvent: false });
      upiControl.setValidators([Validators.required, upiIdValidator()]);
      this.cardDetailsGroup.disable({ emitEvent: false });
    } else if (method === 'Card') {
      upiControl.disable({ emitEvent: false });
      this.cardDetailsGroup.enable({ emitEvent: false });
      cardNumberControl.setValidators([Validators.required, cardNumberValidator()]);
      cardExpiryControl.setValidators([Validators.required, cardExpiryValidator()]);
      cardCvvControl.setValidators([Validators.required, cardCvvValidator()]);
    } else {
      upiControl.disable({ emitEvent: false });
      this.cardDetailsGroup.disable({ emitEvent: false });
    }

    upiControl.updateValueAndValidity({ emitEvent: false });
    cardNumberControl.updateValueAndValidity({ emitEvent: false });
    cardExpiryControl.updateValueAndValidity({ emitEvent: false });
    cardCvvControl.updateValueAndValidity({ emitEvent: false });
  }
}
