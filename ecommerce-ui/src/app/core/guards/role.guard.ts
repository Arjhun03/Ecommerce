
import { inject } from '@angular/core';
import { CanActivateChildFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const roleGuard: CanActivateChildFn = (route) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const user = authService.currentUser;
  const requiredRoles =
    (route.data['roles'] as string[] | undefined) ??
    (route.parent?.data['roles'] as string[] | undefined);

  if (!authService.isAuthenticated || !user) {
    return router.createUrlTree(['/login']);
  }

  if (requiredRoles && !requiredRoles.includes(user.role)) {
    return router.createUrlTree(['/']);
  }

  return true;
};
