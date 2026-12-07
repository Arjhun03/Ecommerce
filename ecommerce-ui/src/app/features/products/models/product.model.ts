
export interface Product {
  productId: number;
  categoryId: number;
  productName: string;
  description: string | null;
  price: number;
  imageUrl: string | null;
  isActive: boolean;
  categoryName: string;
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
