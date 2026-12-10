import { FormControl } from '@angular/forms';
import { describe, expect, it } from 'vitest';

import {
  cardCvvValidator,
  cardExpiryValidator,
  cardNumberValidator,
  noWhitespaceValidator,
  phoneValidator,
  postalCodeValidator,
  upiIdValidator
} from './checkout.validators';

describe('Checkout Validators', () => {
  it('noWhitespaceValidator should reject whitespace-only strings', () => {
    const validator = noWhitespaceValidator();
    expect(validator(new FormControl('   '))).toEqual({ whitespace: true });
    expect(validator(new FormControl('Main Street'))).toBeNull();
  });

  it('postalCodeValidator should accept 5 or 6 digits and reject invalid values', () => {
    const validator = postalCodeValidator();
    expect(validator(new FormControl('560001'))).toBeNull();
    expect(validator(new FormControl('12345'))).toBeNull();
    expect(validator(new FormControl('ABC12'))).toEqual({ invalidPostalCode: true });
    expect(validator(new FormControl('123'))).toEqual({ invalidPostalCode: true });
  });

  it('phoneValidator should validate 10 to 15 digit phone numbers', () => {
    const validator = phoneValidator();
    expect(validator(new FormControl('+919876543210'))).toBeNull();
    expect(validator(new FormControl('9876543210'))).toBeNull();
    expect(validator(new FormControl('12345'))).toEqual({ invalidPhone: true });
  });

  it('upiIdValidator should validate UPI format', () => {
    const validator = upiIdValidator();
    expect(validator(new FormControl('arjhun@okaxis'))).toBeNull();
    expect(validator(new FormControl('invalid-upi'))).toEqual({ invalidUpiId: true });
  });

  it('cardNumberValidator should validate 16-digit card numbers', () => {
    const validator = cardNumberValidator();
    expect(validator(new FormControl('1234 5678 9012 3456'))).toBeNull();
    expect(validator(new FormControl('123456'))).toEqual({ invalidCardNumber: true });
  });

  it('cardExpiryValidator should reject malformed and expired dates', () => {
    const validator = cardExpiryValidator();
    expect(validator(new FormControl('12/30'))).toBeNull();
    expect(validator(new FormControl('13/30'))).toEqual({ invalidCardExpiry: true });
    expect(validator(new FormControl('01/20'))).toEqual({ expiredCard: true });
  });

  it('cardCvvValidator should validate 3 or 4 digit CVV', () => {
    const validator = cardCvvValidator();
    expect(validator(new FormControl('123'))).toBeNull();
    expect(validator(new FormControl('1234'))).toBeNull();
    expect(validator(new FormControl('12'))).toEqual({ invalidCvv: true });
  });
});
