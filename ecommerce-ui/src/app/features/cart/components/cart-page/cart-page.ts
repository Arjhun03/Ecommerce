import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';

import { CartItem } from '../../models/cart.model';
import { CartService } from '../../services/cart.service';

@Component({
  selector: 'app-cart-page',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './cart-page.html',
  styleUrl: './cart-page.scss'
})
export class CartPage implements OnInit {
  private readonly cartService = inject(CartService);

  readonly cart$ = this.cartService.cart$;
  readonly loading$ = this.cartService.loading$;
  readonly error$ = this.cartService.error$;

  updatingItemId: number | null = null;

  ngOnInit(): void {
    this.loadCart();
  }

  loadCart(): void {
    this.cartService.loadCart().subscribe({
      error: () => {
        // Error state is handled in CartService error$ stream.
      }
    });
  }

  increaseQuantity(item: CartItem): void {
    if (item.quantity >= item.availableStock || this.updatingItemId !== null) {
      return;
    }

    this.updatingItemId = item.cartItemId;
    this.cartService.updateItemQuantity(item.cartItemId, item.quantity + 1).subscribe({
      next: () => {
        this.updatingItemId = null;
      },
      error: () => {
        this.updatingItemId = null;
      }
    });
  }

  decreaseQuantity(item: CartItem): void {
    if (item.quantity <= 1 || this.updatingItemId !== null) {
      return;
    }

    this.updatingItemId = item.cartItemId;
    this.cartService.updateItemQuantity(item.cartItemId, item.quantity - 1).subscribe({
      next: () => {
        this.updatingItemId = null;
      },
      error: () => {
        this.updatingItemId = null;
      }
    });
  }

  removeItem(item: CartItem): void {
    if (this.updatingItemId !== null) {
      return;
    }

    this.updatingItemId = item.cartItemId;
    this.cartService.removeItem(item.cartItemId).subscribe({
      next: () => {
        this.updatingItemId = null;
      },
      error: () => {
        this.updatingItemId = null;
      }
    });
  }
}
