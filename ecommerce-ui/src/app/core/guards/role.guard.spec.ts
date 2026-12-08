
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  provideRouter
} from '@angular/router';
import { describe, expect, it, beforeEach } from 'vitest';

import { roleGuard } from './role.guard';
import { AuthService } from '../services/auth.service';

describe('RoleGuard', () => {
  let authServiceMock: {
    isAuthenticated: boolean;
    currentUser: {
      userId: number;
      fullName: string;
      email: string;
      role: string;
    } | null;
  };

  beforeEach(() => {
    authServiceMock = {
      isAuthenticated: true,
      currentUser: {
        userId: 1,
        fullName: 'Test User',
        email: 'test@example.com',
        role: 'Admin'
      }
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

  function executeGuard() {
    const route = {
      data: {},
      parent: {
        data: {
          roles: ['Admin']
        }
      }
    } as unknown as ActivatedRouteSnapshot;

    return TestBed.runInInjectionContext(() =>
      roleGuard(route, {} as RouterStateSnapshot)
    );
  }

  it('should allow Admin users', () => {
    authServiceMock.currentUser!.role = 'Admin';

    expect(executeGuard()).toBe(true);
  });

  it('should redirect Customer users to home', () => {
    authServiceMock.currentUser!.role = 'Customer';

    const result = executeGuard();
    const router = TestBed.inject(Router);

    expect(router.serializeUrl(result as ReturnType<Router['parseUrl']>))
      .toBe('/');
  });

  it('should redirect unauthenticated users to login', () => {
    authServiceMock.isAuthenticated = false;
    authServiceMock.currentUser = null;

    const result = executeGuard();
    const router = TestBed.inject(Router);

    expect(router.serializeUrl(result as ReturnType<Router['parseUrl']>))
      .toBe('/login');
  });
});
