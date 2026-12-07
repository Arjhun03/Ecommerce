
import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { CategoryService } from '../../services/category.service';
import { CreateCategory, UpdateCategory } from '../../models/category.model';

@Component({
  selector: 'app-category-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './category-form.html',
  styleUrl: './category-form.scss'
})
export class CategoryForm implements OnInit {

  private readonly fb = inject(FormBuilder);
  private readonly categoryService = inject(CategoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  categoryId: number | null = null;
  isEditMode = false;
  isSubmitting = false;
  errorMessage = '';

  categoryForm = this.fb.nonNullable.group({
    categoryName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    description: ['', Validators.maxLength(500)],
    isActive: [true]
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');

    if (id) {
      this.categoryId = Number(id);
      this.isEditMode = true;
      this.loadCategory(this.categoryId);
    }
  }

  loadCategory(id: number): void {
    this.categoryService.getById(id).subscribe({
      next: (category) => {
        this.categoryForm.patchValue({
          categoryName: category.categoryName,
          description: category.description ?? '',
          isActive: category.isActive
        });
      },
      error: (error) => {
        console.error('Error loading category:', error);
        this.errorMessage = 'Unable to load category.';
      }
    });
  }

  saveCategory(): void {
    if (this.categoryForm.invalid) {
      this.categoryForm.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;
    this.errorMessage = '';

    const formValue = this.categoryForm.getRawValue();

    if (this.isEditMode && this.categoryId !== null) {
      const updateData: UpdateCategory = {
        categoryName: formValue.categoryName.trim(),
        description: formValue.description.trim() || null,
        isActive: formValue.isActive
      };

      this.categoryService.update(this.categoryId, updateData).subscribe({
        next: () => this.router.navigate(['/admin/categories']),
        error: (error) => this.handleError(error)
      });

    } else {
      const createData: CreateCategory = {
        categoryName: formValue.categoryName.trim(),
        description: formValue.description.trim() || null,
        isActive: formValue.isActive
      };

      this.categoryService.create(createData).subscribe({
        next: () => this.router.navigate(['/admin/categories']),
        error: (error) => this.handleError(error)
      });
    }
  }

  private handleError(error: any): void {
    console.error('Error saving category:', error);

    this.isSubmitting = false;

    if (error.status === 409) {
      this.errorMessage = 'A category with this name already exists.';
    } else {
      this.errorMessage = 'Unable to save category. Please try again.';
    }
  }
}
