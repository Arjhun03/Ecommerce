import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';

import { Order, OrderStatus } from '../../models/order.model';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-admin-orders',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './admin-orders.html',
  styleUrl: './admin-orders.scss'
})
export class AdminOrdersComponent implements OnInit {
  private readonly orderService = inject(OrderService);

  orders = signal<Order[]>([]);
  isLoading = signal(false);
  errorMessage = signal('');
  updatingOrderId = signal<number | null>(null);

  ngOnInit(): void {
    this.loadOrders();
  }

  loadOrders(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.orderService.getAllOrders().subscribe({
      next: data => {
        this.orders.set(data);
        this.isLoading.set(false);
      },
      error: error => {
        this.isLoading.set(false);
        this.errorMessage.set(
          error.error?.message || 'Unable to load orders.'
        );
      }
    });
  }

  getNextStatuses(status: OrderStatus): OrderStatus[] {
    switch (status) {
      case 'Pending':
        return ['Confirmed', 'Cancelled'];
      case 'Confirmed':
        return ['Shipped', 'Cancelled'];
      case 'Shipped':
        return ['Delivered'];
      default:
        return [];
    }
  }

  changeStatus(order: Order, nextStatus: string): void {
    if (!nextStatus || this.updatingOrderId() !== null) {
      return;
    }

    this.updatingOrderId.set(order.orderId);
    this.errorMessage.set('');

    this.orderService
      .updateOrderStatus(order.orderId, nextStatus as OrderStatus)
      .subscribe({
        next: updated => {
          this.updatingOrderId.set(null);
          this.orders.update(list =>
            list.map(item => (item.orderId === updated.orderId ? updated : item))
          );
        },
        error: error => {
          this.updatingOrderId.set(null);
          this.errorMessage.set(
            error.error?.message || 'Unable to update order status.'
          );
        }
      });
  }
}
