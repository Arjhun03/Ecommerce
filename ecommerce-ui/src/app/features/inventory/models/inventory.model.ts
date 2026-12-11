export interface InventoryItem {
  inventoryId: number;
  productId: number;
  productName: string;
  categoryId: number;
  categoryName: string;
  price: number;
  isProductActive: boolean;
  stockQuantity: number;
  reorderLevel: number;
  isLowStock: boolean;
  isOutOfStock: boolean;
  lastUpdated: string;
}

export interface UpdateInventoryRequest {
  stockQuantity: number;
  reorderLevel: number;
}

export interface AdjustStockRequest {
  quantityChange: number;
  reason?: string;
}
