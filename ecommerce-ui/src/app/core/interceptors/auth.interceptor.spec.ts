
import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import {
  HttpClient,
  provideHttpClient,
  withInterceptors
} from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { describe, expect, it, beforeEach, afterEach, vi } from 'vitest';

import { authInterceptor } from './auth.interceptor';
import { AuthService } from '../services/auth.service';
import { API_BASE_URL } from '../services/api-config.service';

describe('AuthInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let router: Router;

  let authServiceMock: {
    accessToken: string | null;
    logout: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    authServiceMock = {
      accessToken: 'test-jwt-token',
      logout: vi.fn()
    };

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(
          withInterceptors([authInterceptor])
        ),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: authServiceMock
        }
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should attach the JWT to API requests', () => {
    http.get(`${API_BASE_URL}/products`).subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);

    expect(request.request.headers.get('Authorization'))
      .toBe('Bearer test-jwt-token');

    request.flush([]);
  });

  it('should not attach a token when no token exists', () => {
    authServiceMock.accessToken = null;

    http.get(`${API_BASE_URL}/products`).subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);

    expect(request.request.headers.has('Authorization')).toBe(false);

    request.flush([]);
  });

  it('should logout and redirect when an API request returns 401', () => {
    const navigateSpy = vi.spyOn(router, 'navigate');

    http.get(`${API_BASE_URL}/products`).subscribe({
      error: () => {}
    });

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);

    request.flush(
      { message: 'Unauthorized' },
      {
        status: 401,
        statusText: 'Unauthorized'
      }
    );

    expect(authServiceMock.logout).toHaveBeenCalled();
    expect(navigateSpy).toHaveBeenCalledWith(['/login']);
  });

  it('should not logout when an API request returns 403', () => {
    const navigateSpy = vi.spyOn(router, 'navigate');

    http.get(`${API_BASE_URL}/products`).subscribe({
      error: () => {}
    });

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);

    request.flush(
      { message: 'Forbidden' },
      {
        status: 403,
        statusText: 'Forbidden'
      }
    );

    expect(authServiceMock.logout).not.toHaveBeenCalled();
    expect(navigateSpy).not.toHaveBeenCalled();
  });
});
