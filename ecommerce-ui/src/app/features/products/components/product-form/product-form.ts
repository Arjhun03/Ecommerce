
import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { ProductService } from '../../services/product.service';
import { CategoryService } from '../../../categories/services/category.service';
import { CreateProduct, UpdateProduct } from '../../models/product.model';
import { Category } from '../../../categories/models/category.model';

@Component({
  selector: 'app-product-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './product-form.html',
  styleUrl: './product-form.scss'
})
export class ProductForm implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly productService = inject(ProductService);
  private readonly categoryService = inject(CategoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  categories: Category[] = [];
  productId: number | null = null;
  isEditMode = false;
  isSubmitting = false;
  errorMessage = '';

  productForm = this.fb.nonNullable.group({
    productName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
    description: ['', Validators.maxLength(1000)],
    categoryId: [0, [Validators.required, Validators.min(1)]],
    price: [0, [Validators.required, Validators.min(0.01)]],
    imageUrl: [''],
    isActive: [true]
  });

  ngOnInit(): void {
    this.loadCategories();

    const id = this.route.snapshot.paramMap.get('id');

    if (id) {
      this.productId = Number(id);
      this.isEditMode = true;
      this.loadProduct(this.productId);
    }
  }

  loadCategories(): void {
    this.categoryService.getAll().subscribe({
      next: (data) => {
        this.categories = data;
      },
      error: (error) => {
        console.error('Error loading categories:', error);
        this.errorMessage = 'Unable to load categories.';
      }
    });
  }

  loadProduct(id: number): void {
    this.productService.getById(id).subscribe({
      next: (product) => {
        this.productForm.patchValue({
          productName: product.productName,
          description: product.description ?? '',
          categoryId: product.categoryId,
          price: product.price,
          imageUrl: product.imageUrl ?? '',
          isActive: product.isActive
        });
      },
      error: (error) => {
        console.error('Error loading product:', error);
        this.errorMessage = 'Unable to load product.';
      }
    });
  }

  saveProduct(): void {
    if (this.productForm.invalid) {
      this.productForm.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;
    this.errorMessage = '';

    const formValue = this.productForm.getRawValue();

    if (this.isEditMode && this.productId !== null) {
      const updateData: UpdateProduct = {
        productName: formValue.productName.trim(),
        description: formValue.description.trim() || null,
        categoryId: formValue.categoryId,
        price: formValue.price,
        imageUrl: formValue.imageUrl.trim() || null,
        isActive: formValue.isActive
      };

      this.productService.update(this.productId, updateData).subscribe({
        next: () => this.router.navigate(['/admin/products']),
        error: (error) => this.handleError(error)
      });
    } else {
      const createData: CreateProduct = {
        productName: formValue.productName.trim(),
        description: formValue.description.trim() || null,
        categoryId: formValue.categoryId,
        price: formValue.price,
        imageUrl: formValue.imageUrl.trim() || null,
        isActive: formValue.isActive
      };

      this.productService.create(createData).subscribe({
        next: () => this.router.navigate(['/admin/products']),
        error: (error) => this.handleError(error)
      });
    }
  }

  private handleError(error: any): void {
    console.error('Error saving product:', error);
    this.isSubmitting = false;

    if (error.status === 400) {
      this.errorMessage = 'Please check the product details and selected category.';
    } else {
      this.errorMessage = 'Unable to save product. Please try again.';
    }
  }
}
