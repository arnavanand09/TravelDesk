import { Injectable } from '@angular/core';
import { CanActivate, ActivatedRouteSnapshot, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Injectable({
  providedIn: 'root'
})
export class RoleGuard implements CanActivate {
  constructor(private authService: AuthService, private router: Router) {}

  canActivate(route: ActivatedRouteSnapshot): boolean {
    const expectedRoles = route.data['roles'] as Array<string>;
    
    if (!this.authService.isLoggedIn()) {
      this.router.navigate(['/login']);
      return false;
    }

    if (!expectedRoles || expectedRoles.length === 0) {
      return true;
    }

    const hasRole = this.authService.hasAnyRole(expectedRoles);
    if (!hasRole) {
      // Show unauthorized message or redirect to appropriate dashboard
      console.warn('Access denied: User does not have required role');
      this.authService.redirectToDashboard();
      return false;
    }

    return true;
  }
}
