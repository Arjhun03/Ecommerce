import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import {
  BehaviorSubject,
  Observable,
  catchError,
  finalize,
  map,
  tap,
  throwError
} from 'rxjs';

import { API_BASE_URL } from '../../../core/services/api-config.service';
import {
  AddCartItemRequest,
  Cart,
  UpdateCartItemRequest
} from '../models/cart.model';

const EMPTY_CART: Cart = {
  cartId: 0,
  userId: 0,
  items: [],
  totalItems: 0,
  totalAmount: 0,
  updatedAt: ''
};

@Injectable({
  providedIn: 'root'
})
export class CartService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${API_BASE_URL}/cart`;

  private readonly cartSubject = new BehaviorSubject<Cart>(EMPTY_CART);
  private readonly loadingSubject = new BehaviorSubject<boolean>(false);
  private readonly errorSubject = new BehaviorSubject<string>('');

  readonly cart$ = this.cartSubject.asObservable();
  readonly loading$ = this.loadingSubject.asObservable();
  readonly error$ = this.errorSubject.asObservable();

  readonly cartItemCount$ = this.cart$.pipe(
    map(cart => cart.totalItems)
  );

  readonly cartTotal$ = this.cart$.pipe(
    map(cart => cart.totalAmount)
  );

  get currentCart(): Cart {
    return this.cartSubject.value;
  }

  loadCart(): Observable<Cart> {
    this.loadingSubject.next(true);
    this.errorSubject.next('');

    return this.http.get<Cart>(this.apiUrl).pipe(
      tap(cart => this.cartSubject.next(cart)),
      catchError((error: HttpErrorResponse) =>
        this.handleError(error, 'Unable to load shopping cart.')
      ),
      finalize(() => this.loadingSubject.next(false))
    );
  }

  addItem(productId: number, quantity = 1): Observable<Cart> {
    this.errorSubject.next('');
    const payload: AddCartItemRequest = { productId, quantity };

    return this.http.post<Cart>(`${this.apiUrl}/items`, payload).pipe(
      tap(cart => this.cartSubject.next(cart)),
      catchError((error: HttpErrorResponse) =>
        this.handleError(error, 'Unable to add product to cart.')
      )
    );
  }

  updateItemQuantity(cartItemId: number, quantity: number): Observable<Cart> {
    this.errorSubject.next('');
    const payload: UpdateCartItemRequest = { quantity };

    return this.http.put<Cart>(`${this.apiUrl}/items/${cartItemId}`, payload).pipe(
      tap(cart => this.cartSubject.next(cart)),
      catchError((error: HttpErrorResponse) =>
        this.handleError(error, 'Unable to update item quantity.')
      )
    );
  }

  removeItem(cartItemId: number): Observable<Cart> {
    this.errorSubject.next('');

    return this.http.delete<Cart>(`${this.apiUrl}/items/${cartItemId}`).pipe(
      tap(cart => this.cartSubject.next(cart)),
      catchError((error: HttpErrorResponse) =>
        this.handleError(error, 'Unable to remove item from cart.')
      )
    );
  }

  clearLocalCart(): void {
    this.cartSubject.next(EMPTY_CART);
    this.errorSubject.next('');
    this.loadingSubject.next(false);
  }

  clearError(): void {
    this.errorSubject.next('');
  }

  private handleError(
    error: HttpErrorResponse,
    fallbackMessage: string
  ): Observable<never> {
    const serverMessage =
      typeof error.error === 'string'
        ? error.error
        : error.error?.message;

    const message =
      error.status === 403
        ? 'Customer account required to manage shopping cart.'
        : serverMessage || fallbackMessage;

    this.errorSubject.next(message);
    return throwError(() => error);
  }
}
