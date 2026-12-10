import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export function noWhitespaceValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (typeof value !== 'string' || value.length === 0) {
      return null;
    }

    return value.trim().length === 0 ? { whitespace: true } : null;
  };
}

export function postalCodeValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = (control.value ?? '').toString().trim();
    if (!value) {
      return null;
    }

    return /^\d{5,6}$/.test(value) ? null : { invalidPostalCode: true };
  };
}

export function phoneValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = (control.value ?? '').toString().trim();
    if (!value) {
      return null;
    }

    return /^\+?[0-9]{10,15}$/.test(value) ? null : { invalidPhone: true };
  };
}

export function upiIdValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = (control.value ?? '').toString().trim();
    if (!value) {
      return null;
    }

    return /^[\w.-]{2,}@[a-zA-Z]{2,}$/.test(value)
      ? null
      : { invalidUpiId: true };
  };
}

export function cardNumberValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = (control.value ?? '').toString().replace(/[\s-]/g, '');
    if (!raw) {
      return null;
    }

    return /^\d{16}$/.test(raw) ? null : { invalidCardNumber: true };
  };
}

export function cardExpiryValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = (control.value ?? '').toString().trim();
    if (!value) {
      return null;
    }

    const match = /^(0[1-9]|1[0-2])\/(\d{2})$/.exec(value);
    if (!match) {
      return { invalidCardExpiry: true };
    }

    const month = Number(match[1]);
    const year = 2000 + Number(match[2]);
    const now = new Date();
    const currentYear = now.getFullYear();
    const currentMonth = now.getMonth() + 1;

    if (year < currentYear || (year === currentYear && month < currentMonth)) {
      return { expiredCard: true };
    }

    return null;
  };
}

export function cardCvvValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = (control.value ?? '').toString().trim();
    if (!value) {
      return null;
    }

    return /^\d{3,4}$/.test(value) ? null : { invalidCvv: true };
  };
}
