import { Routes } from '@angular/router';

import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

import { Home } from './features/home/home';
import { ProductCatalog } from './features/products/components/product-catalog/product-catalog';
import { CartPage } from './features/cart/components/cart-page/cart-page';
import { CheckoutComponent } from './features/orders/components/checkout/checkout';
import { OrderHistoryComponent } from './features/orders/components/order-history/order-history';
import { AdminOrdersComponent } from './features/orders/components/admin-orders/admin-orders';
import { AdminDashboardComponent } from './features/dashboard/components/admin-dashboard/admin-dashboard';
import { InventoryManagementComponent } from './features/inventory/components/inventory-management/inventory-management';
import { Login } from './features/auth/login/login';
import { Register } from './features/auth/register/register';

import { CategoryList } from './features/categories/components/category-list/category-list';
import { CategoryForm } from './features/categories/components/category-form/category-form';
import { ProductList } from './features/products/components/product-list/product-list';
import { ProductForm } from './features/products/components/product-form/product-form';

import { CustomerLayout } from './layouts/customer-layout/customer-layout';
import { AdminLayout } from './layouts/admin-layout/admin-layout';

export const routes: Routes = [
  // Customer pages
  {
    path: '',
    component: CustomerLayout,
    children: [
      { path: '', component: Home },
      { path: 'products', component: ProductCatalog },
      { path: 'cart', component: CartPage, canActivate: [authGuard] },
      { path: 'checkout', component: CheckoutComponent, canActivate: [authGuard] },
      { path: 'orders', component: OrderHistoryComponent, canActivate: [authGuard] },
      { path: 'login', component: Login },
      { path: 'register', component: Register }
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
      { path: 'dashboard', component: AdminDashboardComponent },
      { path: 'categories', component: CategoryList },
      { path: 'categories/new', component: CategoryForm },
      { path: 'categories/edit/:id', component: CategoryForm },
      { path: 'products', component: ProductList },
      { path: 'products/new', component: ProductForm },
      { path: 'products/edit/:id', component: ProductForm },
      { path: 'inventory', component: InventoryManagementComponent },
      { path: 'orders', component: AdminOrdersComponent }
    ]
  },

  // Unknown URLs go to the home page
  { path: '**', redirectTo: '' }
];
