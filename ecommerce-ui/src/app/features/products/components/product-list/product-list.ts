
import {
  Component,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';

import { Product } from '../../models/product.model';
import { ProductService } from '../../services/product.service';

import { Category } from '../../../categories/models/category.model';
import { CategoryService } from '../../../categories/services/category.service';

@Component({
  selector: 'app-product-list',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './product-list.html',
  styleUrl: './product-list.scss'
})
export class ProductList implements OnInit {

  private readonly productService = inject(ProductService);
  private readonly categoryService = inject(CategoryService);
  private readonly cdr = inject(ChangeDetectorRef);

  products: Product[] = [];
  categories: Category[] = [];

  selectedCategoryId: number | null = null;
  isLoading = false;
  errorMessage = '';

  ngOnInit(): void {
    this.loadCategories();
    this.loadProducts();
  }

  loadCategories(): void {

    this.categoryService.getAll().subscribe({

      next: (data) => {
        console.log('Categories received:', data);

        this.categories = data;
        this.cdr.markForCheck();
      },

      error: (error) => {
        console.error('Error loading categories:', error);

        this.cdr.markForCheck();
      }

    });
  }

  loadProducts(): void {

    this.isLoading = true;
    this.errorMessage = '';

    const categoryId = this.selectedCategoryId ?? undefined;

    this.productService.getAll(categoryId).subscribe({

      next: (data) => {
        console.log('Products received:', data);

        this.products = data;
        this.isLoading = false;

        this.cdr.markForCheck();
      },

      error: (error) => {
        console.error('Product API error:', error);

        this.errorMessage =
          'Unable to load products. Please try again.';

        this.isLoading = false;

        this.cdr.markForCheck();
      }

    });
  }

  onCategoryChange(value: string): void {

    this.selectedCategoryId = value
      ? Number(value)
      : null;

    this.loadProducts();
  }

  deleteProduct(id: number, name: string): void {

    const confirmed = window.confirm(
      `Are you sure you want to delete "${name}"?`
    );

    if (!confirmed) {
      return;
    }

    this.productService.delete(id).subscribe({

      next: () => {
        this.loadProducts();
      },

      error: (error) => {
        console.error('Error deleting product:', error);

        this.errorMessage =
          'Unable to delete product. Please try again.';

        this.cdr.markForCheck();
      }

    });
  }
}
