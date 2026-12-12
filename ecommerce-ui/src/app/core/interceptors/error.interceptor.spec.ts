import { TestBed } from '@angular/core/testing';
import {
  HttpClient,
  provideHttpClient,
  withInterceptors
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { errorInterceptor } from './error.interceptor';
import { LoadingService } from '../services/loading.service';
import { NotificationService } from '../services/notification.service';
import { API_BASE_URL } from '../services/api-config.service';

describe('errorInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let loadingService: LoadingService;
  let notificationService: NotificationService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting()
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    loadingService = TestBed.inject(LoadingService);
    notificationService = TestBed.inject(NotificationService);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should track loading state during API requests', () => {
    http.get(`${API_BASE_URL}/products`).subscribe();
    expect(loadingService.isLoading()).toBe(true);

    httpMock.expectOne(`${API_BASE_URL}/products`).flush([]);
    expect(loadingService.isLoading()).toBe(false);
  });

  it('should notify on 500 server error and rethrow', () => {
    let status = 0;

    http.get(`${API_BASE_URL}/orders/my`).subscribe({
      error: err => {
        status = err.status;
      }
    });

    httpMock
      .expectOne(`${API_BASE_URL}/orders/my`)
      .flush(
        { message: 'Database error' },
        { status: 500, statusText: 'Internal Server Error' }
      );

    expect(status).toBe(500);
    expect(notificationService.notification()).toEqual({
      type: 'error',
      message: 'Database error'
    });
    expect(loadingService.isLoading()).toBe(false);
  });

  it('should notify on 403 forbidden error', () => {
    http.get(`${API_BASE_URL}/inventory`).subscribe({ error: () => {} });

    httpMock
      .expectOne(`${API_BASE_URL}/inventory`)
      .flush(
        { message: 'Forbidden' },
        { status: 403, statusText: 'Forbidden' }
      );

    expect(notificationService.notification()).toEqual({
      type: 'error',
      message: 'Forbidden'
    });
  });
});
