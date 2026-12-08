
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

import { CategoryForm } from './category-form';
import { API_BASE_URL } from '../../../../core/services/api-config.service';

describe('CategoryForm', () => {
  let fixture: ComponentFixture<CategoryForm>;
  let component: CategoryForm;
  let httpMock: HttpTestingController;

  const apiUrl = `${API_BASE_URL}/categories`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [CategoryForm],
      providers: [
        provideRouter([
          {
            path: 'admin/categories',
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

    fixture = TestBed.createComponent(CategoryForm);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  it('should mark the form invalid when category name is empty', () => {
    component.categoryForm.controls.categoryName.setValue('');

    expect(component.categoryForm.invalid).toBe(true);
  });

  it('should mark the form invalid when category name is too short', () => {
    component.categoryForm.controls.categoryName.setValue('A');

    expect(
      component.categoryForm.controls.categoryName.invalid
    ).toBe(true);
  });

  it('should create a category with valid form data', () => {
    component.categoryForm.setValue({
      categoryName: 'Clothing',
      description: 'Fashion products',
      isActive: true
    });

    component.saveCategory();

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('POST');
    expect(request.request.body.categoryName).toBe('Clothing');

    request.flush({
      categoryId: 2,
      categoryName: 'Clothing',
      description: 'Fashion products',
      isActive: true,
      productCount: 0
    });
  });

  it('should display an error when category name already exists', () => {
    component.categoryForm.setValue({
      categoryName: 'Clothing',
      description: 'Fashion products',
      isActive: true
    });

    component.saveCategory();

    const request = httpMock.expectOne(apiUrl);

    request.flush(
      { message: 'Category already exists' },
      {
        status: 409,
        statusText: 'Conflict'
      }
    );

    expect(component.errorMessage).toBe(
      'A category with this name already exists.'
    );

    expect(component.isSubmitting).toBe(false);
  });
});
