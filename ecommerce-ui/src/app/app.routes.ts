import { Routes } from '@angular/router';

import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

import { Home } from './features/home/home';
import { CustomerLayout } from './layouts/customer-layout/customer-layout';
import { AdminLayout } from './layouts/admin-layout/admin-layout';

export const routes: Routes = [
  // Customer pages
  {
    path: '',
    component: CustomerLayout,
    children: [
      { path: '', component: Home },
      {
        path: 'products',
        loadComponent: () =>
          import('./features/products/components/product-catalog/product-catalog')
            .then(m => m.ProductCatalog)
      },
      {
        path: 'cart',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/cart/components/cart-page/cart-page')
            .then(m => m.CartPage)
      },
      {
        path: 'checkout',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/orders/components/checkout/checkout')
            .then(m => m.CheckoutComponent)
      },
      {
        path: 'orders',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./features/orders/components/order-history/order-history')
            .then(m => m.OrderHistoryComponent)
      },
      {
        path: 'login',
        loadComponent: () =>
          import('./features/auth/login/login')
            .then(m => m.Login)
      },
      {
        path: 'register',
        loadComponent: () =>
          import('./features/auth/register/register')
            .then(m => m.Register)
      }
    ]
  },

  // Admin pages (authentication and Admin role required)
  {
    path: 'admin',
    component: AdminLayout,
    canActivate: [authGuard],
    canActivateChild: [roleGuard],
    data: { roles: ['Admin'] },
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/components/admin-dashboard/admin-dashboard')
            .then(m => m.AdminDashboardComponent)
      },
      {
        path: 'categories',
        loadComponent: () =>
          import('./features/categories/components/category-list/category-list')
            .then(m => m.CategoryList)
      },
      {
        path: 'categories/new',
        loadComponent: () =>
          import('./features/categories/components/category-form/category-form')
            .then(m => m.CategoryForm)
      },
      {
        path: 'categories/edit/:id',
        loadComponent: () =>
          import('./features/categories/components/category-form/category-form')
            .then(m => m.CategoryForm)
      },
      {
        path: 'products',
        loadComponent: () =>
          import('./features/products/components/product-list/product-list')
            .then(m => m.ProductList)
      },
      {
        path: 'products/new',
        loadComponent: () =>
          import('./features/products/components/product-form/product-form')
            .then(m => m.ProductForm)
      },
      {
        path: 'products/edit/:id',
        loadComponent: () =>
          import('./features/products/components/product-form/product-form')
            .then(m => m.ProductForm)
      },
      {
        path: 'inventory',
        loadComponent: () =>
          import('./features/inventory/components/inventory-management/inventory-management')
            .then(m => m.InventoryManagementComponent)
      },
      {
        path: 'orders',
        loadComponent: () =>
          import('./features/orders/components/admin-orders/admin-orders')
            .then(m => m.AdminOrdersComponent)
      }
    ]
  },

  // Unknown URLs go to the home page
  { path: '**', redirectTo: '' }
];
