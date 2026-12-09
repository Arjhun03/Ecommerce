
import { Component, input, output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Product } from '../../models/product.model';

@Component({
  selector: 'app-product-card',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './product-card.html',
  styleUrl: './product-card.scss'
})
export class ProductCard {
  product = input.required<Product>();
  showAddToCart = input<boolean>(false);
  isAdding = input<boolean>(false);
  addToCart = output<Product>();

  get isInStock(): boolean {
    const item = this.product();
    if (!item.isActive) {
      return false;
    }

    if (item.stockQuantity === undefined) {
      return true;
    }

    return item.stockQuantity > 0;
  }

  get availabilityLabel(): string {
    const item = this.product();
    if (!item.isActive) {
      return 'Unavailable';
    }

    if (item.stockQuantity === undefined) {
      return 'Available';
    }

    return item.stockQuantity > 0
      ? `In Stock (${item.stockQuantity})`
      : 'Out of Stock';
  }

  onAddToCart(): void {
    if (this.isInStock && !this.isAdding()) {
      this.addToCart.emit(this.product());
    }
  }
}
