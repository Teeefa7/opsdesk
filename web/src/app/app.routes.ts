import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/auth';
import { Shell } from './layout/shell';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./pages/login').then(m => m.LoginPage) },
  {
    path: '', component: Shell, canActivate: [authGuard], children: [
      { path: '', loadComponent: () => import('./pages/dashboard').then(m => m.DashboardPage) },
      { path: 'orders', loadComponent: () => import('./pages/orders').then(m => m.OrdersPage) },
      { path: 'products', loadComponent: () => import('./pages/products').then(m => m.ProductsPage) },
      { path: 'reports', canActivate: [roleGuard('Admin', 'Manager')], loadComponent: () => import('./pages/reports').then(m => m.ReportsPage) },
      { path: 'users', canActivate: [roleGuard('Admin')], loadComponent: () => import('./pages/users').then(m => m.UsersPage) },
      { path: 'audit', canActivate: [roleGuard('Admin')], loadComponent: () => import('./pages/audit').then(m => m.AuditPage) },
    ],
  },
  { path: '**', redirectTo: '' },
];
