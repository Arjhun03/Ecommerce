
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  provideRouter,
  ActivatedRoute,
  convertToParamMap
} from '@angular/router';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it
} from 'vitest';

import { ProductForm } from './product-form';
import { API_BASE_URL } from '../../../../core/services/api-config.service';

describe('ProductForm', () => {
  let fixture: ComponentFixture<ProductForm>;
  let component: ProductForm;
  let httpMock: HttpTestingController;

  const categoriesUrl = `${API_BASE_URL}/categories`;
  const productsUrl = `${API_BASE_URL}/products`;

  const mockCategories = [
    {
      categoryId: 1,
      categoryName: 'Electronic Devices',
      description: 'Electronic products',
      isActive: true,
      productCount: 1
    }
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProductForm],
      providers: [
        provideRouter([
          {
            path: 'admin/products',
            children: []
          }
        ]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({})
            }
          }
        },
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    fixture = TestBed.createComponent(ProductForm);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  function loadCategories(): void {
    fixture.detectChanges();

    const request = httpMock.expectOne(categoriesUrl);

    expect(request.request.method).toBe('GET');

    request.flush(mockCategories);
  }

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  it('should load categories when the component initializes', () => {
    loadCategories();

    expect(component.categories.length).toBe(1);
    expect(component.categories[0].categoryName).toBe(
      'Electronic Devices'
    );
  });

  it('should mark the form invalid when product name is empty', () => {
    component.productForm.controls.productName.setValue('');

    expect(component.productForm.invalid).toBe(true);
  });

  it('should mark the form invalid when price is zero', () => {
    component.productForm.controls.price.setValue(0);

    expect(component.productForm.controls.price.invalid).toBe(true);
  });

  it('should mark the form invalid when category is not selected', () => {
    component.productForm.controls.categoryId.setValue(0);

    expect(component.productForm.controls.categoryId.invalid).toBe(true);
  });

  it('should create a product with valid form data', () => {
    loadCategories();

    component.productForm.setValue({
      productName: 'Wireless Keyboard',
      description: 'Bluetooth keyboard',
      categoryId: 1,
      price: 1499,
      imageUrl: '',
      isActive: true
    });

    component.saveProduct();

    const request = httpMock.expectOne(productsUrl);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      productName: 'Wireless Keyboard',
      description: 'Bluetooth keyboard',
      categoryId: 1,
      price: 1499,
      imageUrl: null,
      isActive: true
    });

    request.flush({
      productId: 2,
      productName: 'Wireless Keyboard',
      description: 'Bluetooth keyboard',
      categoryId: 1,
      categoryName: 'Electronic Devices',
      price: 1499,
      imageUrl: null,
      isActive: true
    });
  });

  it('should display an error when the API rejects product details', () => {
    loadCategories();

    component.productForm.setValue({
      productName: 'Wireless Keyboard',
      description: 'Bluetooth keyboard',
      categoryId: 1,
      price: 1499,
      imageUrl: '',
      isActive: true
    });

    component.saveProduct();

    const request = httpMock.expectOne(productsUrl);

    request.flush(
      { message: 'Invalid category' },
      {
        status: 400,
        statusText: 'Bad Request'
      }
    );

    expect(component.errorMessage).toBe(
      'Please check the product details and selected category.'
    );

    expect(component.isSubmitting).toBe(false);
  });
});
