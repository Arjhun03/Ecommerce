
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';

import { CategoryList } from './category-list';
import { API_BASE_URL } from '../../../../core/services/api-config.service';

describe('CategoryList', () => {
  let fixture: ReturnType<typeof TestBed.createComponent<CategoryList>>;
  let httpMock: HttpTestingController;

  const apiUrl = `${API_BASE_URL}/categories`;

  const mockCategories = [
    {
      categoryId: 1,
      categoryName: 'Electronic Devices',
      description: 'Electronic products',
      isActive: true,
      productCount: 1
    },
    {
      categoryId: 2,
      categoryName: 'Clothing',
      description: 'Fashion products',
      isActive: true,
      productCount: 0
    }
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [CategoryList],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    fixture = TestBed.createComponent(CategoryList);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create the component', () => {
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should display categories received from the API', () => {
    fixture.detectChanges();

    const request = httpMock.expectOne(apiUrl);
    request.flush(mockCategories);

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent)
      .toContain('Electronic Devices');

    expect(fixture.nativeElement.textContent)
      .toContain('Clothing');
  });

  it('should stop loading after receiving categories', () => {
    fixture.detectChanges();

    const request = httpMock.expectOne(apiUrl);
    request.flush(mockCategories);

    expect(fixture.componentInstance.isLoading).toBe(false);
  });

  it('should display an error when the API request fails', () => {
    fixture.detectChanges();

    const request = httpMock.expectOne(apiUrl);
    request.flush('Server error', {
      status: 500,
      statusText: 'Internal Server Error'
    });

    fixture.detectChanges();

    expect(fixture.componentInstance.isLoading).toBe(false);
    expect(fixture.componentInstance.errorMessage)
      .toContain('Unable to load categories');
  });
});
