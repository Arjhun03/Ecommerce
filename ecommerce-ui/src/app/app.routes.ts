
import { Routes } from '@angular/router';

import { CustomerLayout } from './layouts/customer-layout/customer-layout';
import { AdminLayout } from './layouts/admin-layout/admin-layout';
import { Home } from './features/home/home';

import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

export const routes: Routes = [
  // Customer pages
  {
    path: '',
    component: CustomerLayout,
    children: [
      {
        path: '',
        component: Home
      },
      {
        path: 'products',
        loadComponent: () =>
          import('./features/products/components/product-catalog/product-catalog')
            .then(page => page.ProductCatalog)
      },
      {
        path: 'cart',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/cart/components/cart-page/cart-page')
            .then(page => page.CartPage)
      },
      {
        path: 'login',
        loadComponent: () =>
          import('./features/auth/login/login')
            .then(page => page.Login)
      },
      {
        path: 'register',
        loadComponent: () =>
          import('./features/auth/register/register')
            .then(page => page.Register)
      }
    ]
  },

  // Admin pages - Admin role required
  {
    path: 'admin',
    component: AdminLayout,
    canActivate: [authGuard],
    canActivateChild: [roleGuard],
    data: {
      roles: ['Admin']
    },
    children: [
      {
        path: '',
        redirectTo: 'categories',
        pathMatch: 'full'
      },
      {
        path: 'categories',
        loadComponent: () =>
          import('./features/categories/components/category-list/category-list')
            .then(page => page.CategoryList)
      },
      {
        path: 'categories/new',
        loadComponent: () =>
          import('./features/categories/components/category-form/category-form')
            .then(page => page.CategoryForm)
      },
      {
        path: 'categories/edit/:id',
        loadComponent: () =>
          import('./features/categories/components/category-form/category-form')
            .then(page => page.CategoryForm)
      },
      {
        path: 'products',
        loadComponent: () =>
          import('./features/products/components/product-list/product-list')
            .then(page => page.ProductList)
      },
      {
        path: 'products/new',
        loadComponent: () =>
          import('./features/products/components/product-form/product-form')
            .then(page => page.ProductForm)
      },
      {
        path: 'products/edit/:id',
        loadComponent: () =>
          import('./features/products/components/product-form/product-form')
            .then(page => page.ProductForm)
      }
    ]
  },

  // Unknown URLs
  {
    path: '**',
    redirectTo: ''
  }
];
