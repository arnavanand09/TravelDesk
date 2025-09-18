import { Routes } from '@angular/router';
import { RoleGuard } from './guards/role-guard';
import { AuthGuard } from './guards/auth-guard';


export const routes: Routes = [
  { path: '', redirectTo: '/login', pathMatch: 'full' },
  { 
    path: 'login', 
    loadComponent: () => import('./login/login').then(m => m.Login)
  },
  {
    path: 'admin',
    loadComponent: () => import('./components/admin-dashboard/admin-dashboard').then(m => m.AdminDashboard),
    canActivate: [AuthGuard, RoleGuard],
    data: { roles: ['Admin'] }
  },
  {
    path: 'manager',
    loadComponent: () => import('./components/manager-dashboard/manager-dashboard').then(m => m.ManagerDashboard),
    canActivate: [AuthGuard, RoleGuard],
    data: { roles: ['Manager'] }
  },
  {
    path: 'travel-admin',
    loadComponent: () => import('./components/travel-admin-dashboard/travel-admin-dashboard').then(m => m.TravelAdminDashboard),
    canActivate: [AuthGuard, RoleGuard],
    data: { roles: ['Travel Admin'] }
  },
  {
    path: 'employee',
    loadComponent: () => import('./components/employee-dashboard/employee-dashboard').then(m => m.EmployeeDashboard),
    canActivate: [AuthGuard, RoleGuard],
    data: { roles: ['Employee', 'Manager', 'Admin'] } // Allow multiple roles
  },
  {
    path: '**',
    redirectTo: '/login'
  }
];