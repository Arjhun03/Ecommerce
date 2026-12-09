import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi
} from 'vitest';

import { ProductCatalog } from './product-catalog';
import { API_BASE_URL } from '../../../../core/services/api-config.service';
import { AuthService } from '../../../../core/services/auth.service';
import { Product } from '../../models/product.model';

describe('ProductCatalog', () => {
  let component: ProductCatalog;
  let fixture: ComponentFixture<ProductCatalog>;
  let httpMock: HttpTestingController;
  let router: Router;

  const productsUrl = `${API_BASE_URL}/products`;
  const categoriesUrl = `${API_BASE_URL}/categories`;
  const cartItemsUrl = `${API_BASE_URL}/cart/items`;

  const mockCategories = [
    {
      categoryId: 1,
      categoryName: 'Electronics',
      description: 'Devices',
      isActive: true,
      productCount: 2
    }
  ];

  const mockProducts: Product[] = [
    {
      productId: 1,
      categoryId: 1,
      productName: 'Alpha Phone',
      description: 'Smartphone',
      price: 25000,
      imageUrl: null,
      isActive: true,
      categoryName: 'Electronics',
      stockQuantity: 6,
      isInStock: true
    },
    {
      productId: 2,
      categoryId: 1,
      productName: 'Beta Laptop',
      description: 'Ultrabook',
      price: 85000,
      imageUrl: null,
      isActive: true,
      categoryName: 'Electronics',
      stockQuantity: 3,
      isInStock: true
    }
  ];

  beforeEach(async () => {
    sessionStorage.clear();

    await TestBed.configureTestingModule({
      imports: [ProductCatalog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([])
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    fixture = TestBed.createComponent(ProductCatalog);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
    sessionStorage.clear();
    httpMock.verify();
    vi.restoreAllMocks();
  });

  function flushInitialRequests(
    items = mockProducts,
    totalRecords = items.length,
    totalPages = 1
  ): void {
    const categoriesReq = httpMock.expectOne(categoriesUrl);
    categoriesReq.flush(mockCategories);

    const productsReq = httpMock.expectOne(
      req => req.url === productsUrl && req.params.get('pageNumber') === '1'
    );
    productsReq.flush({
      items,
      pageNumber: 1,
      pageSize: 8,
      totalRecords,
      totalPages
    });

    fixture.detectChanges();
  }

  it('should load categories and paginated products on init', () => {
    expect(fixture.nativeElement.textContent).toContain('Loading products...');

    flushInitialRequests();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Alpha Phone');
    expect(text).toContain('Beta Laptop');
    expect(text).toContain('In Stock (6)');
  });

  it('should debounce search input and query matching products', () => {
    vi.useFakeTimers();
    flushInitialRequests();

    component.onSearchInput('phone');
    vi.advanceTimersByTime(300);

    const searchReq = httpMock.expectOne(
      req =>
        req.url === productsUrl &&
        req.params.get('search') === 'phone' &&
        req.params.get('pageNumber') === '1'
    );

    searchReq.flush({
      items: [mockProducts[0]],
      pageNumber: 1,
      pageSize: 8,
      totalRecords: 1,
      totalPages: 1
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Alpha Phone');
    expect(fixture.nativeElement.textContent).not.toContain('Beta Laptop');
  });

  it('should filter by category, price range, and sort options', () => {
    flushInitialRequests();

    component.onCategoryChange('1');
    const categoryReq = httpMock.expectOne(
      req => req.url === productsUrl && req.params.get('categoryId') === '1'
    );
    categoryReq.flush({
      items: mockProducts,
      pageNumber: 1,
      pageSize: 8,
      totalRecords: 2,
      totalPages: 1
    });

    component.minPriceInput = '10000';
    component.maxPriceInput = '50000';
    component.applyPriceFilters();
    const priceReq = httpMock.expectOne(
      req =>
        req.url === productsUrl &&
        req.params.get('minPrice') === '10000' &&
        req.params.get('maxPrice') === '50000'
    );
    priceReq.flush({
      items: [mockProducts[0]],
      pageNumber: 1,
      pageSize: 8,
      totalRecords: 1,
      totalPages: 1
    });

    component.sortBy = 'price';
    component.sortOrder = 'desc';
    component.onSortChange();
    const sortReq = httpMock.expectOne(
      req =>
        req.url === productsUrl &&
        req.params.get('sortBy') === 'price' &&
        req.params.get('sortOrder') === 'desc'
    );
    sortReq.flush({
      items: [mockProducts[0]],
      pageNumber: 1,
      pageSize: 8,
      totalRecords: 1,
      totalPages: 1
    });

    expect(component.filterError()).toBe('');
  });

  it('should show validation error when minPrice exceeds maxPrice', () => {
    flushInitialRequests();

    component.minPriceInput = '5000';
    component.maxPriceInput = '1000';
    component.applyPriceFilters();
    fixture.detectChanges();

    expect(component.filterError()).toBe(
      'Minimum price cannot be greater than maximum price.'
    );
  });

  it('should request next page on pagination click', () => {
    flushInitialRequests(mockProducts, 16, 2);

    component.goToPage(2, 2);

    const page2Req = httpMock.expectOne(
      req => req.url === productsUrl && req.params.get('pageNumber') === '2'
    );
    page2Req.flush({
      items: [mockProducts[1]],
      pageNumber: 2,
      pageSize: 8,
      totalRecords: 16,
      totalPages: 2
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Page 2 of 2');
  });

  it('should display an error message when catalog request fails', () => {
    const categoriesReq = httpMock.expectOne(categoriesUrl);
    categoriesReq.flush(mockCategories);

    const productsReq = httpMock.expectOne(
      req => req.url === productsUrl && req.params.get('pageNumber') === '1'
    );
    productsReq.flush(
      { message: 'Server error' },
      { status: 500, statusText: 'Internal Server Error' }
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Unable to load products. Please try again.'
    );
  });

  it('should redirect unauthenticated users to login when adding to cart', () => {
    flushInitialRequests();
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.onAddToCart(mockProducts[0]);

    expect(navigateSpy).toHaveBeenCalledWith(['/login']);
  });

  it('should add product to cart for authenticated customer', () => {
    sessionStorage.setItem('ecommerce_access_token', 'jwt-token');
    sessionStorage.setItem(
      'ecommerce_current_user',
      JSON.stringify({
        userId: 3,
        fullName: 'Customer One',
        email: 'customer@example.com',
        role: 'Customer'
      })
    );

    const authService = TestBed.inject(AuthService);
    vi.spyOn(authService, 'isAuthenticated', 'get').mockReturnValue(true);
    vi.spyOn(authService, 'currentUser', 'get').mockReturnValue({
      userId: 3,
      fullName: 'Customer One',
      email: 'customer@example.com',
      role: 'Customer'
    });

    flushInitialRequests();

    component.onAddToCart(mockProducts[0]);

    const addReq = httpMock.expectOne(cartItemsUrl);
    expect(addReq.request.method).toBe('POST');
    expect(addReq.request.body).toEqual({ productId: 1, quantity: 1 });
    addReq.flush({
      cartId: 1,
      userId: 3,
      items: [],
      totalItems: 1,
      totalAmount: 25000,
      updatedAt: '2026-12-09T00:00:00Z'
    });
    fixture.detectChanges();

    expect(component.cartFeedbackMessage()).toContain('"Alpha Phone" added to cart.');
  });
});
