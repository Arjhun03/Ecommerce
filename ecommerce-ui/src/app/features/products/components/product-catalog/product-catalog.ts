import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  BehaviorSubject,
  Observable,
  Subject,
  catchError,
  debounceTime,
  distinctUntilChanged,
  map,
  of,
  startWith,
  switchMap,
  tap
} from 'rxjs';

import {
  PagedResult,
  Product,
  ProductSearchParams
} from '../../models/product.model';
import { ProductService } from '../../services/product.service';
import { Category } from '../../../categories/models/category.model';
import { CategoryService } from '../../../categories/services/category.service';
import { CartService } from '../../../cart/services/cart.service';
import { AuthService } from '../../../../core/services/auth.service';
import { ProductCard } from '../product-card/product-card';

export interface CatalogViewState {
  result: PagedResult<Product>;
  isLoading: boolean;
  errorMessage: string;
}

const DEFAULT_QUERY: ProductSearchParams = {
  search: '',
  categoryId: null,
  minPrice: null,
  maxPrice: null,
  pageNumber: 1,
  pageSize: 8,
  sortBy: 'name',
  sortOrder: 'asc',
  activeOnly: true
};

@Component({
  selector: 'app-product-catalog',
  standalone: true,
  imports: [CommonModule, ProductCard],
  templateUrl: './product-catalog.html',
  styleUrl: './product-catalog.scss'
})
export class ProductCatalog implements OnInit {
  private readonly productService = inject(ProductService);
  private readonly categoryService = inject(CategoryService);
  private readonly cartService = inject(CartService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  private readonly searchSubject = new Subject<string>();
  private readonly querySubject = new BehaviorSubject<ProductSearchParams>({
    ...DEFAULT_QUERY
  });

  readonly query$ = this.querySubject.asObservable();

  readonly categories$: Observable<Category[]> = this.categoryService.getAll().pipe(
    map(categories => categories.filter(category => category.isActive)),
    catchError(() => of([]))
  );

  readonly catalogState$: Observable<CatalogViewState> = this.querySubject.pipe(
    switchMap(query =>
      this.productService.searchProducts(query).pipe(
        map(result => ({
          result,
          isLoading: false,
          errorMessage: ''
        })),
        startWith({
          result: {
            items: [],
            pageNumber: query.pageNumber,
            pageSize: query.pageSize,
            totalRecords: 0,
            totalPages: 0
          },
          isLoading: true,
          errorMessage: ''
        }),
        catchError(() =>
          of({
            result: {
              items: [],
              pageNumber: query.pageNumber,
              pageSize: query.pageSize,
              totalRecords: 0,
              totalPages: 0
            },
            isLoading: false,
            errorMessage: 'Unable to load products. Please try again.'
          })
        )
      )
    )
  );

  searchTerm = '';
  selectedCategoryId = '';
  minPriceInput = '';
  maxPriceInput = '';
  sortBy: 'name' | 'price' = 'name';
  sortOrder: 'asc' | 'desc' = 'asc';
  pageSize = 8;

  addingProductId = signal<number | null>(null);
  cartFeedbackMessage = signal('');
  cartFeedbackError = signal(false);
  filterError = signal('');

  ngOnInit(): void {
    this.searchSubject
      .pipe(
        map(term => term.trim()),
        debounceTime(300),
        distinctUntilChanged(),
        tap(search =>
          this.updateQuery({
            search,
            pageNumber: 1
          })
        ),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe();
  }

  onSearchInput(value: string): void {
    this.searchTerm = value;
    this.searchSubject.next(value);
  }

  onCategoryChange(value: string): void {
    this.selectedCategoryId = value;
    this.updateQuery({
      categoryId: value ? Number(value) : null,
      pageNumber: 1
    });
  }

  applyPriceFilters(): void {
    const minPrice = this.minPriceInput.trim() ? Number(this.minPriceInput) : null;
    const maxPrice = this.maxPriceInput.trim() ? Number(this.maxPriceInput) : null;

    if ((minPrice !== null && (Number.isNaN(minPrice) || minPrice < 0)) ||
        (maxPrice !== null && (Number.isNaN(maxPrice) || maxPrice < 0))) {
      this.filterError.set('Prices must be zero or positive numbers.');
      return;
    }

    if (minPrice !== null && maxPrice !== null && minPrice > maxPrice) {
      this.filterError.set('Minimum price cannot be greater than maximum price.');
      return;
    }

    this.filterError.set('');
    this.updateQuery({
      minPrice,
      maxPrice,
      pageNumber: 1
    });
  }

  onSortByChange(value: string): void {
    this.sortBy = value === 'price' ? 'price' : 'name';
    this.onSortChange();
  }

  onSortOrderChange(value: string): void {
    this.sortOrder = value === 'desc' ? 'desc' : 'asc';
    this.onSortChange();
  }

  onSortChange(): void {
    this.updateQuery({
      sortBy: this.sortBy,
      sortOrder: this.sortOrder,
      pageNumber: 1
    });
  }

  onPageSizeChange(value: string): void {
    const size = Number(value);
    if (!Number.isNaN(size) && size > 0) {
      this.pageSize = size;
      this.updateQuery({
        pageSize: size,
        pageNumber: 1
      });
    }
  }

  goToPage(page: number, totalPages: number): void {
    if (page < 1 || page > totalPages) {
      return;
    }

    this.updateQuery({ pageNumber: page });
  }

  clearFilters(): void {
    this.searchTerm = '';
    this.selectedCategoryId = '';
    this.minPriceInput = '';
    this.maxPriceInput = '';
    this.sortBy = 'name';
    this.sortOrder = 'asc';
    this.pageSize = 8;
    this.filterError.set('');

    this.querySubject.next({ ...DEFAULT_QUERY });
  }

  retry(): void {
    this.querySubject.next({ ...this.querySubject.value });
  }

  onAddToCart(product: Product): void {
    this.cartFeedbackMessage.set('');
    this.cartFeedbackError.set(false);

    if (!this.authService.isAuthenticated) {
      void this.router.navigate(['/login']);
      return;
    }

    if (this.authService.currentUser?.role.toLowerCase() !== 'customer') {
      this.cartFeedbackMessage.set('Customer account required to add items to cart.');
      this.cartFeedbackError.set(true);
      return;
    }

    this.addingProductId.set(product.productId);

    this.cartService.addItem(product.productId, 1).subscribe({
      next: () => {
        this.addingProductId.set(null);
        this.cartFeedbackMessage.set(`"${product.productName}" added to cart.`);
        this.cartFeedbackError.set(false);
      },
      error: (error) => {
        this.addingProductId.set(null);
        this.cartFeedbackMessage.set(
          error.error?.message || 'Unable to add product to cart.'
        );
        this.cartFeedbackError.set(true);
      }
    });
  }

  getPageNumbers(totalPages: number): number[] {
    return Array.from({ length: totalPages }, (_, index) => index + 1);
  }

  private updateQuery(patch: Partial<ProductSearchParams>): void {
    this.querySubject.next({
      ...this.querySubject.value,
      ...patch
    });
  }
}
