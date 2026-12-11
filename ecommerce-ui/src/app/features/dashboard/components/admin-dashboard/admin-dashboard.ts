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
import { RouterLink } from '@angular/router';

import { DashboardService } from '../../services/dashboard.service';
import { InventoryService } from '../../../inventory/services/inventory.service';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './admin-dashboard.html',
  styleUrl: './admin-dashboard.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AdminDashboardComponent implements OnInit {
  private readonly dashboardService = inject(DashboardService);
  private readonly inventoryService = inject(InventoryService);

  readonly summary = this.dashboardService.summary;
  readonly isLoading = this.dashboardService.isLoading;
  readonly errorMessage = this.dashboardService.errorMessage;
  readonly lastRefreshed = this.dashboardService.lastRefreshed;
  readonly totalStockAlerts = this.dashboardService.totalStockAlerts;
  readonly averageOrderValue = this.dashboardService.averageOrderValue;

  readonly inventoryItems = this.inventoryService.items;
  readonly alertStatusMessage = signal('');

  readonly activeProductRatio = computed(() => {
    const data = this.summary();
    if (!data || data.totalProducts === 0) {
      return 0;
    }

    return Math.round((data.activeProducts / data.totalProducts) * 100);
  });

  readonly hasLowStockAlerts = computed(() => this.totalStockAlerts() > 0);

  constructor() {
    effect(() => {
      const data = this.summary();
      if (!data) {
        this.alertStatusMessage.set('');
        return;
      }

      const alerts = data.lowStockCount + data.outOfStockCount;
      this.alertStatusMessage.set(
        alerts > 0
          ? `${alerts} product(s) require inventory attention.`
          : 'All inventory stock levels are healthy.'
      );
    });
  }

  ngOnInit(): void {
    this.refreshDashboard();
  }

  refreshDashboard(): void {
    this.dashboardService.loadSummary().subscribe({
      error: () => {
        // Error state managed in DashboardService signal.
      }
    });
  }
}
