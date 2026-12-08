
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi
} from 'vitest';

import { ProductList } from './product-list';
import { API_BASE_URL } from '../../../../core/services/api-config.service';

describe('ProductList', () => {
  let component: ProductList;
  let fixture: ComponentFixture<ProductList>;
  let httpMock: HttpTestingController;

  const productsUrl = `${API_BASE_URL}/products`;
  const categoriesUrl = `${API_BASE_URL}/categories`;

  const mockProducts = [
    {
      productId: 1,
      categoryId: 1,
      productName: 'MacBook Air M4',
      description: 'Apple laptop',
      price: 99999,
      imageUrl: null,
      isActive: true,
      categoryName: 'Electronic Devices'
    },
    {
      productId: 2,
      categoryId: 1,
      productName: 'Wireless Mouse',
      description: 'Bluetooth mouse',
      price: 1500,
      imageUrl: null,
      isActive: true,
      categoryName: 'Electronic Devices'
    }
  ];

  const mockCategories = [
    {
      categoryId: 1,
      categoryName: 'Electronic Devices',
      description: 'Electronic products',
      isActive: true,
      productCount: 2
    }
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductList],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([])
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);

    fixture = TestBed.createComponent(ProductList);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
    vi.restoreAllMocks();
  });

  function flushInitialRequests(): void {
    const categoriesRequest = httpMock.expectOne(categoriesUrl);
    expect(categoriesRequest.request.method).toBe('GET');
    categoriesRequest.flush(mockCategories);

    const productsRequest = httpMock.expectOne(productsUrl);
    expect(productsRequest.request.method).toBe('GET');
    productsRequest.flush(mockProducts);

    fixture.detectChanges();
  }

  it('should create the component', () => {
    expect(component).toBeTruthy();

    flushInitialRequests();
  });

  it('should display products received from the API', () => {
    flushInitialRequests();

    const pageText = fixture.nativeElement.textContent;

    expect(pageText).toContain('MacBook Air M4');
    expect(pageText).toContain('Wireless Mouse');
  });

  it('should stop loading after receiving products', () => {
    expect(component.isLoading).toBe(true);

    flushInitialRequests();

    expect(component.isLoading).toBe(false);
  });

  it('should display an error when the product API request fails', () => {
    const categoriesRequest = httpMock.expectOne(categoriesUrl);
    categoriesRequest.flush(mockCategories);

    const productsRequest = httpMock.expectOne(productsUrl);

    productsRequest.flush(
      { message: 'Server error' },
      {
        status: 500,
        statusText: 'Internal Server Error'
      }
    );

    fixture.detectChanges();

    expect(component.isLoading).toBe(false);
    expect(component.errorMessage).toBe(
      'Unable to load products. Please try again.'
    );
  });

  it('should delete a product after confirmation', () => {
    flushInitialRequests();

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    component.deleteProduct(1, 'MacBook Air M4');

    const deleteRequest = httpMock.expectOne(`${productsUrl}/1`);

    expect(deleteRequest.request.method).toBe('DELETE');

    deleteRequest.flush(null);

    const reloadRequest = httpMock.expectOne(productsUrl);

    expect(reloadRequest.request.method).toBe('GET');

    reloadRequest.flush([mockProducts[1]]);

    fixture.detectChanges();

    expect(window.confirm).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).not.toContain(
      'MacBook Air M4'
    );
    expect(fixture.nativeElement.textContent).toContain('Wireless Mouse');
  });
});
