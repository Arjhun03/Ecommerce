import { InventoryItem } from '../../inventory/models/inventory.model';

export interface OrderStatusBreakdown {
  status: string;
  orderCount: number;
  totalAmount: number;
}

export interface CategorySales {
  categoryId: number;
  categoryName: string;
  unitsSold: number;
  totalRevenue: number;
}

export interface TopProduct {
  productId: number;
  productName: string;
  unitsSold: number;
  totalRevenue: number;
}

export interface RecentOrder {
  orderId: number;
  customerName: string;
  orderDate: string;
  totalAmount: number;
  status: string;
}

export interface DashboardSummary {
  totalProducts: number;
  activeProducts: number;
  totalCategories: number;
  totalCustomers: number;
  totalOrders: number;
  totalRevenue: number;
  lowStockCount: number;
  outOfStockCount: number;
  ordersByStatus: OrderStatusBreakdown[];
  categorySales: CategorySales[];
  topSellingProducts: TopProduct[];
  lowStockItems: InventoryItem[];
  recentOrders: RecentOrder[];
}
