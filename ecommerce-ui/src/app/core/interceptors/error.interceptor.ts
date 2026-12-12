import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, finalize, throwError } from 'rxjs';

import { API_BASE_URL } from '../services/api-config.service';
import { LoadingService } from '../services/loading.service';
import { NotificationService } from '../services/notification.service';

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const loadingService = inject(LoadingService);
  const notificationService = inject(NotificationService);

  const isApiRequest = request.url.startsWith(API_BASE_URL);
  if (isApiRequest) {
    loadingService.start();
  }

  return next(request).pipe(
    catchError((error: HttpErrorResponse) => {
      if (isApiRequest) {
        if (error.status === 0) {
          notificationService.showError(
            'Unable to reach the server. Please check your connection.'
          );
        } else if (error.status === 403) {
          notificationService.showError(
            error.error?.message || 'You do not have permission for this action.'
          );
        } else if (error.status >= 500) {
          notificationService.showError(
            error.error?.message || 'A server error occurred. Please try again.'
          );
        }
      }

      return throwError(() => error);
    }),
    finalize(() => {
      if (isApiRequest) {
        loadingService.stop();
      }
    })
  );
};
