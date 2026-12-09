import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, RouterOutlet } from '@angular/router';

import { AuthService } from '../../core/services/auth.service';
import { CartService } from '../../features/cart/services/cart.service';

@Component({
  selector: 'app-customer-layout',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterOutlet],
  templateUrl: './customer-layout.html',
  styleUrl: './customer-layout.scss'
})
export class CustomerLayout implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly cartService = inject(CartService);
  private readonly router = inject(Router);

  readonly currentUser$ = this.authService.currentUser$;
  readonly cartItemCount$ = this.cartService.cartItemCount$;

  ngOnInit(): void {
    const user = this.authService.currentUser;
    if (this.authService.isAuthenticated && user?.role.toLowerCase() === 'customer') {
      this.cartService.loadCart().subscribe({
        error: () => {
          // Ignore initial badge fetch errors when token expires or offline.
        }
      });
    }
  }

  logout(): void {
    this.authService.logout();
    this.cartService.clearLocalCart();
    void this.router.navigate(['/login']);
  }
}
