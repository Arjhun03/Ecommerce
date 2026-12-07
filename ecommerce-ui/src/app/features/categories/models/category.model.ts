
export interface Category {
  categoryId: number;
  categoryName: string;
  description: string | null;
  isActive: boolean;
  productCount: number;
}

export interface CreateCategory {
  categoryName: string;
  description: string | null;
  isActive: boolean;
}

export interface UpdateCategory {
  categoryName: string;
  description: string | null;
  isActive: boolean;
}
