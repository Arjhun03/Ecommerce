
export interface Product {
  productId: number;
  categoryId: number;
  productName: string;
  description: string | null;
  price: number;
  imageUrl: string | null;
  isActive: boolean;
  categoryName: string;
  stockQuantity?: number;
  isInStock?: boolean;
}

export interface ProductSearchParams {
  search?: string;
  categoryId?: number | null;
  minPrice?: number | null;
  maxPrice?: number | null;
  pageNumber: number;
  pageSize: number;
  sortBy?: 'name' | 'price';
  sortOrder?: 'asc' | 'desc';
  activeOnly?: boolean;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalRecords: number;
  totalPages: number;
}

export interface CreateProduct {
  categoryId: number;
  productName: string;
  description: string | null;
  price: number;
  imageUrl: string | null;
  isActive: boolean;
}

export interface UpdateProduct {
  categoryId: number;
  productName: string;
  description: string | null;
  price: number;
  imageUrl: string | null;
  isActive: boolean;
}
