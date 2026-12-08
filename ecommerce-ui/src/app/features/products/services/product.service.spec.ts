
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
});
