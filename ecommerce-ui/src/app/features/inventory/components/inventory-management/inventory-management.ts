import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  effect,
  inject,
  signal
} from '@angular/core';
import { CommonModule } from '@angular/common';

import { InventoryItem } from '../../models/inventory.model';
import {
  InventoryFilter,
  InventoryService
} from '../../services/inventory.service';

@Component({
  selector: 'app-inventory-management',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './inventory-management.html',
  styleUrl: './inventory-management.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class InventoryManagementComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);

  readonly isLoading = this.inventoryService.isLoading;
  readonly errorMessage = this.inventoryService.errorMessage;
  readonly activeFilter = this.inventoryService.filter;
  readonly lowStockCount = this.inventoryService.lowStockCount;
  readonly outOfStockCount = this.inventoryService.outOfStockCount;
  readonly totalUnitsInStock = this.inventoryService.totalUnitsInStock;

  readonly searchTerm = signal('');
  readonly updatingProductId = signal<number | null>(null);
  readonly editingProductId = signal<number | null>(null);
  readonly editStockInput = signal(0);
  readonly editReorderInput = signal(0);
  readonly statusFeedback = signal('');

  readonly visibleItems = computed(() => {
    const query = this.searchTerm().trim().toLowerCase();
    const filtered = this.inventoryService.filteredItems();

    if (!query) {
      return filtered;
    }

    return filtered.filter(
      item =>
        item.productName.toLowerCase().includes(query) ||
        item.categoryName.toLowerCase().includes(query)
    );
  });

  constructor() {
    effect(() => {
      // Clear previous feedback banner when the admin switches filter tabs.
      this.activeFilter();
      this.statusFeedback.set('');
    });
  }

  ngOnInit(): void {
    this.loadInventory();
  }

  loadInventory(): void {
    this.inventoryService.loadInventory().subscribe({
      error: () => {
        // Handled via InventoryService errorMessage signal.
      }
    });
  }

  setFilter(filter: InventoryFilter): void {
    this.inventoryService.setFilter(filter);
  }

  onSearchChange(value: string): void {
    this.searchTerm.set(value);
  }

  adjustStock(item: InventoryItem, delta: number): void {
    if (this.updatingProductId() !== null) {
      return;
    }

    this.updatingProductId.set(item.productId);
    this.statusFeedback.set('');

    this.inventoryService
      .adjustStock(item.productId, {
        quantityChange: delta,
        reason: delta > 0 ? 'Manual restock' : 'Manual adjustment'
      })
      .subscribe({
        next: updated => {
          this.updatingProductId.set(null);
          this.statusFeedback.set(
            `Updated "${updated.productName}" stock to ${updated.stockQuantity}.`
          );
        },
        error: () => {
          this.updatingProductId.set(null);
        }
      });
  }

  startEdit(item: InventoryItem): void {
    this.editingProductId.set(item.productId);
    this.editStockInput.set(item.stockQuantity);
    this.editReorderInput.set(item.reorderLevel);
    this.statusFeedback.set('');
  }

  cancelEdit(): void {
    this.editingProductId.set(null);
  }

  saveEdit(item: InventoryItem): void {
    const stock = this.editStockInput();
    const reorder = this.editReorderInput();

    if (stock < 0 || reorder < 0 || Number.isNaN(stock) || Number.isNaN(reorder)) {
      return;
    }

    this.updatingProductId.set(item.productId);

    this.inventoryService
      .updateInventory(item.productId, {
        stockQuantity: stock,
        reorderLevel: reorder
      })
      .subscribe({
        next: updated => {
          this.updatingProductId.set(null);
          this.editingProductId.set(null);
          this.statusFeedback.set(
            `Saved "${updated.productName}" (Stock: ${updated.stockQuantity}, Reorder: ${updated.reorderLevel}).`
          );
        },
        error: () => {
          this.updatingProductId.set(null);
        }
      });
  }
}
