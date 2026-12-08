
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

import { AuthService } from '../services/auth.service';
import { API_BASE_URL } from '../services/api-config.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const token = authService.accessToken;
  const isApiRequest = request.url.startsWith(API_BASE_URL);

  const isAuthEndpoint =
    request.url.includes('/auth/login') ||
    request.url.includes('/auth/register');

  const modifiedRequest =
    token && isApiRequest
      ? request.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`
        }
      })
      : request;

  return next(modifiedRequest).pipe(
    catchError((error: HttpErrorResponse) => {
      if (
        error.status === 401 &&
        token &&
        isApiRequest &&
        !isAuthEndpoint
      ) {
        authService.logout();
        void router.navigate(['/login']);
      }

      return throwError(() => error);
    })
  );
};
