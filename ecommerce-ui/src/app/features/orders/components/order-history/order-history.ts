import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { Order } from '../../models/order.model';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-order-history',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './order-history.html',
  styleUrl: './order-history.scss'
})
export class OrderHistoryComponent implements OnInit {
  private readonly orderService = inject(OrderService);
  private readonly route = inject(ActivatedRoute);

  orders = signal<Order[]>([]);
  isLoading = signal(false);
  errorMessage = signal('');
  successMessage = signal('');
  cancellingOrderId = signal<number | null>(null);

  ngOnInit(): void {
    const placedId = this.route.snapshot.queryParamMap.get('placedOrderId');
    if (placedId) {
      this.successMessage.set(`Order #${placedId} placed successfully!`);
    }

    this.loadOrders();
  }

  loadOrders(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.orderService.getMyOrders().subscribe({
      next: data => {
        this.orders.set(data);
        this.isLoading.set(false);
      },
      error: error => {
        this.isLoading.set(false);
        this.errorMessage.set(
          error.error?.message || 'Unable to load your orders. Please try again.'
        );
      }
    });
  }

  canCancel(order: Order): boolean {
    return order.status === 'Pending' || order.status === 'Confirmed';
  }

  cancelOrder(order: Order): void {
    if (!this.canCancel(order) || this.cancellingOrderId() !== null) {
      return;
    }

    this.cancellingOrderId.set(order.orderId);
    this.errorMessage.set('');
    this.successMessage.set('');

    this.orderService.cancelOrder(order.orderId).subscribe({
      next: updated => {
        this.cancellingOrderId.set(null);
        this.orders.update(list =>
          list.map(item => (item.orderId === updated.orderId ? updated : item))
        );
        this.successMessage.set(`Order #${updated.orderId} has been cancelled.`);
      },
      error: error => {
        this.cancellingOrderId.set(null);
        this.errorMessage.set(
          error.error?.message || 'Unable to cancel order.'
        );
      }
    });
  }
}
