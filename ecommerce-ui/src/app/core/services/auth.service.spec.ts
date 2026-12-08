import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { AuthService } from './auth.service';
import { API_BASE_URL } from './api-config.service';

import {
  LoginResponse,
  RegisterResponse
} from '../models/auth.models';

describe('AuthService', () => {
  let service: AuthService;
  let httpTestingController: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        AuthService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(AuthService);
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify();
    sessionStorage.clear();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should register a new user', () => {
    const request = {
      fullName: 'Test Customer',
      email: 'customer@example.com',
      password: 'Test@12345'
    };

    const response: RegisterResponse = {
      userId: 1,
      fullName: 'Test Customer',
      email: 'customer@example.com',
      role: 'Customer',
      createdAt: '2026-12-09T00:00:00Z'
    };

    service.register(request).subscribe(result => {
      expect(result).toEqual(response);
    });

    const httpRequest = httpTestingController.expectOne(
      `${API_BASE_URL}/auth/register`
    );

    expect(httpRequest.request.method).toBe('POST');
    expect(httpRequest.request.body).toEqual(request);

    httpRequest.flush(response);
  });

  it('should login and store the access token and user', () => {
    const loginRequest = {
      email: 'customer@example.com',
      password: 'Test@12345'
    };

    const loginResponse: LoginResponse = {
      accessToken: 'test-access-token',
      tokenType: 'Bearer',
      expiresAt: '2026-12-09T01:00:00Z',
      userId: 1,
      fullName: 'Test Customer',
      email: 'customer@example.com',
      role: 'Customer'
    };

    service.login(loginRequest).subscribe(result => {
      expect(result).toEqual(loginResponse);
    });

    const httpRequest = httpTestingController.expectOne(
      `${API_BASE_URL}/auth/login`
    );

    expect(httpRequest.request.method).toBe('POST');
    httpRequest.flush(loginResponse);

    expect(service.accessToken).toBe('test-access-token');
    expect(service.isAuthenticated).toBe(true);

    expect(service.currentUser).toEqual({
      userId: 1,
      fullName: 'Test Customer',
      email: 'customer@example.com',
      role: 'Customer'
    });

    expect(
      sessionStorage.getItem('ecommerce_access_token')
    ).toBe('test-access-token');
  });

  it('should logout and clear the session', () => {
    sessionStorage.setItem(
      'ecommerce_access_token',
      'test-access-token'
    );

    sessionStorage.setItem(
      'ecommerce_current_user',
      JSON.stringify({
        userId: 1,
        fullName: 'Test Customer',
        email: 'customer@example.com',
        role: 'Customer'
      })
    );

    service.logout();

    expect(service.accessToken).toBeNull();
    expect(service.currentUser).toBeNull();
    expect(service.isAuthenticated).toBe(false);

    expect(
      sessionStorage.getItem('ecommerce_access_token')
    ).toBeNull();
  });
});
