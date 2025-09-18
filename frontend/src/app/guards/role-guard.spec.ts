import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router } from '@angular/router';
import { RoleGuard } from './role-guard';
import { AuthService } from '../services/auth.service';

describe('RoleGuard', () => {
  let guard: RoleGuard;
  let authService: jasmine.SpyObj<AuthService>;
  let router: jasmine.SpyObj<Router>;

  beforeEach(() => {
    const authServiceSpy = jasmine.createSpyObj('AuthService', ['isLoggedIn', 'hasAnyRole', 'redirectToDashboard']);
    const routerSpy = jasmine.createSpyObj('Router', ['navigate']);

    TestBed.configureTestingModule({
      providers: [
        RoleGuard,
        { provide: AuthService, useValue: authServiceSpy },
        { provide: Router, useValue: routerSpy }
      ]
    });

    guard = TestBed.inject(RoleGuard);
    authService = TestBed.inject(AuthService) as jasmine.SpyObj<AuthService>;
    router = TestBed.inject(Router) as jasmine.SpyObj<Router>;
  });

  it('should be created', () => {
    expect(guard).toBeTruthy();
  });

  it('should prevent activation and navigate to login if user is not logged in', () => {
    authService.isLoggedIn.and.returnValue(false);
    const route = { data: { roles: ['Admin'] } } as any;
    expect(guard.canActivate(route)).toBe(false);
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('should allow activation if user is logged in and no roles are expected', () => {
    authService.isLoggedIn.and.returnValue(true);
    const route = { data: {} } as any;
    expect(guard.canActivate(route)).toBe(true);
  });

  it('should allow activation if user has the required role', () => {
    authService.isLoggedIn.and.returnValue(true);
    authService.hasAnyRole.and.returnValue(true);
    const route = { data: { roles: ['Admin'] } } as any;
    expect(guard.canActivate(route)).toBe(true);
  });

  it('should prevent activation and redirect to dashboard if user does not have the required role', () => {
    authService.isLoggedIn.and.returnValue(true);
    authService.hasAnyRole.and.returnValue(false);
    const route = { data: { roles: ['Admin'] } } as any;
    expect(guard.canActivate(route)).toBe(false);
    expect(authService.redirectToDashboard).toHaveBeenCalled();
  });
});