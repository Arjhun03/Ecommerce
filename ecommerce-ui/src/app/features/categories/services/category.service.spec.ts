
import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';

import { CategoryService } from './category.service';
import { API_BASE_URL } from '../../../core/services/api-config.service';
import { Category } from '../models/category.model';

describe('CategoryService', () => {
  let service: CategoryService;
  let httpMock: HttpTestingController;

  const apiUrl = `${API_BASE_URL}/categories`;

  const mockCategory: Category = {
    categoryId: 1,
    categoryName: 'Electronic Devices',
    description: 'Electronic products',
    isActive: true,
    productCount: 1
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(CategoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should retrieve all categories', () => {
    service.getAll().subscribe(categories => {
      expect(categories.length).toBe(1);
      expect(categories[0].categoryName).toBe('Electronic Devices');
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush([mockCategory]);
  });

  it('should retrieve a category by ID', () => {
    service.getById(1).subscribe(category => {
      expect(category).toEqual(mockCategory);
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('GET');

    request.flush(mockCategory);
  });

  it('should create a category', () => {
    const newCategory = {
      categoryName: 'Clothing',
      description: 'Fashion products',
      isActive: true
    };

    service.create(newCategory).subscribe(category => {
      expect(category.categoryName).toBe('Clothing');
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(newCategory);

    request.flush({
      ...mockCategory,
      categoryId: 2,
      categoryName: 'Clothing'
    });
  });

  it('should update a category', () => {
    const updatedCategory = {
      categoryName: 'Updated Electronics',
      description: 'Updated description',
      isActive: true
    };

    service.update(1, updatedCategory).subscribe(category => {
      expect(category.categoryName).toBe('Updated Electronics');
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(updatedCategory);

    request.flush({
      ...mockCategory,
      categoryName: 'Updated Electronics'
    });
  });

  it('should delete a category', () => {
    service.delete(1).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('DELETE');

    request.flush(null);
  });
});
