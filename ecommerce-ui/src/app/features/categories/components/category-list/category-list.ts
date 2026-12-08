
import {
  Component,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';

import { Category } from '../../models/category.model';
import { CategoryService } from '../../services/category.service';

@Component({
  selector: 'app-category-list',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './category-list.html',
  styleUrl: './category-list.scss'
})
export class CategoryList implements OnInit {

  private readonly categoryService = inject(CategoryService);
  private readonly cdr = inject(ChangeDetectorRef);

  categories: Category[] = [];
  isLoading = false;
  errorMessage = '';

  ngOnInit(): void {
    this.loadCategories();
  }

  loadCategories(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.categoryService.getAll().subscribe({

      next: (data) => {
        console.log('Categories received:', data);

        this.categories = data;
        this.isLoading = false;

        this.cdr.markForCheck();
      },

      error: (error) => {
        console.error('Category API error:', error);

        this.errorMessage =
          'Unable to load categories. Please try again.';

        this.isLoading = false;

        this.cdr.markForCheck();
      }

    });
  }

  deleteCategory(id: number, name: string): void {

    const confirmed = window.confirm(
      `Are you sure you want to delete "${name}"?`
    );

    if (!confirmed) {
      return;
    }

    this.categoryService.delete(id).subscribe({

      next: () => {
        this.loadCategories();
      },

      error: (error) => {
        console.error('Error deleting category:', error);

        if (error.status === 409) {
          this.errorMessage =
            'This category cannot be deleted because it contains products.';
        } else {
          this.errorMessage =
            'Unable to delete category. Please try again.';
        }

        this.cdr.markForCheck();
      }

    });
  }
}
