
import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';

import { ProductService } from './product.service';
import { API_BASE_URL } from '../../../core/services/api-config.service';
import { Product } from '../models/product.model';

describe('ProductService', () => {
  let service: ProductService;
  let httpMock: HttpTestingController;

  const apiUrl = `${API_BASE_URL}/products`;

  const mockProduct: Product = {
    productId: 1,
    categoryId: 1,
    productName: 'MacBook',
    description: 'MacBook M4 Air',
    price: 99999,
    imageUrl: null,
    isActive: true,
    categoryName: 'Electronic Devices'
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(ProductService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should retrieve all products', () => {
    service.getAll().subscribe(products => {
      expect(products.length).toBe(1);
      expect(products[0].productName).toBe('MacBook');
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush([mockProduct]);
  });

  it('should filter products by category ID', () => {
    service.getAll(1).subscribe(products => {
      expect(products.length).toBe(1);
      expect(products[0].categoryId).toBe(1);
    });

    const request = httpMock.expectOne(
      request => request.url === apiUrl &&
        request.params.get('categoryId') === '1'
    );

    expect(request.request.method).toBe('GET');

    request.flush([mockProduct]);
  });

  it('should retrieve a product by ID', () => {
    service.getById(1).subscribe(product => {
      expect(product).toEqual(mockProduct);
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('GET');

    request.flush(mockProduct);
  });

  it('should create a product', () => {
    const newProduct = {
      categoryId: 1,
      productName: 'Wireless Keyboard',
      description: 'Bluetooth keyboard',
      price: 1499,
      imageUrl: null,
      isActive: true
    };

    service.create(newProduct).subscribe(product => {
      expect(product.productName).toBe('Wireless Keyboard');
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(newProduct);

    request.flush({
      ...mockProduct,
      productName: 'Wireless Keyboard'
    });
  });

  it('should update a product', () => {
    const updatedProduct = {
      categoryId: 1,
      productName: 'Updated MacBook',
      description: 'Updated description',
      price: 109999,
      imageUrl: null,
      isActive: true
    };

    service.update(1, updatedProduct).subscribe(product => {
      expect(product.productName).toBe('Updated MacBook');
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(updatedProduct);

    request.flush({
      ...mockProduct,
      productName: 'Updated MacBook',
      price: 109999
    });
  });

  it('should delete a product', () => {
    service.delete(1).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('DELETE');

    request.flush(null);
  });

  it('should search products with filters, sorting, and pagination parameters', () => {
    const pagedResponse = {
      items: [{ ...mockProduct, stockQuantity: 5, isInStock: true }],
      pageNumber: 2,
      pageSize: 8,
      totalRecords: 10,
      totalPages: 2
    };

    service.searchProducts({
      search: 'macbook',
      categoryId: 1,
      minPrice: 50000,
      maxPrice: 120000,
      pageNumber: 2,
      pageSize: 8,
      sortBy: 'price',
      sortOrder: 'desc',
      activeOnly: true
    }).subscribe(result => {
      expect(result.items.length).toBe(1);
      expect(result.pageNumber).toBe(2);
      expect(result.totalRecords).toBe(10);
      expect(result.totalPages).toBe(2);
    });

    const request = httpMock.expectOne(
      req =>
        req.url === apiUrl &&
        req.params.get('search') === 'macbook' &&
        req.params.get('categoryId') === '1' &&
        req.params.get('minPrice') === '50000' &&
        req.params.get('maxPrice') === '120000' &&
        req.params.get('pageNumber') === '2' &&
        req.params.get('pageSize') === '8' &&
        req.params.get('sortBy') === 'price' &&
        req.params.get('sortOrder') === 'desc' &&
        req.params.get('activeOnly') === 'true'
    );

    expect(request.request.method).toBe('GET');
    request.flush(pagedResponse);
  });
});
