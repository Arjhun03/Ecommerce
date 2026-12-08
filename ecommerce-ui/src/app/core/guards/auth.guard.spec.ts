
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  provideRouter
} from '@angular/router';
import { describe, expect, it, beforeEach } from 'vitest';

import { authGuard } from './auth.guard';
import { AuthService } from '../services/auth.service';

describe('AuthGuard', () => {
  let authServiceMock: { isAuthenticated: boolean };

  beforeEach(() => {
    authServiceMock = {
      isAuthenticated: false
    };

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: authServiceMock
        }
      ]
    });
  });

  it('should allow authenticated users', () => {
    authServiceMock.isAuthenticated = true;

    const result = TestBed.runInInjectionContext(() =>
      authGuard(
        {} as ActivatedRouteSnapshot,
        {} as RouterStateSnapshot
      )
    );

    expect(result).toBe(true);
  });

  it('should redirect unauthenticated users to login', () => {
    authServiceMock.isAuthenticated = false;

    const result = TestBed.runInInjectionContext(() =>
      authGuard(
        {} as ActivatedRouteSnapshot,
        {} as RouterStateSnapshot
      )
    );

    const router = TestBed.inject(Router);

    expect(router.serializeUrl(result as ReturnType<Router['parseUrl']>))
      .toBe('/login');
  });
});
