import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, of } from 'rxjs';
import { map, catchError } from 'rxjs/operators';
import { Router } from '@angular/router';
import { environment } from '../../environments/environment';

export interface User {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  role: string;
  department: string;
  managerName?: string;
}

export interface LoginRequest {
  email: string;
  password: string;
  rememberMe: boolean;
}

export interface LoginResponse {
  success: boolean;
  token: string;
  user: User;
  message?: string;
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly apiUrl = environment.apiUrl; // Update with your actual API URL
  private currentUserSubject = new BehaviorSubject<User | null>(null);
  public currentUser$ = this.currentUserSubject.asObservable();

  constructor(private http: HttpClient, private router: Router) {
    this.loadStoredUser();
  }

  private loadStoredUser(): void {
    const token = this.getToken();
    const userId = localStorage.getItem('userId'); // Get user ID
    const userRole = localStorage.getItem('userRole');
    const userName = localStorage.getItem('userName');
    const userEmail = localStorage.getItem('userEmail');

    if (token && userId && userRole && userName && userEmail) {
      const [firstName, lastName] = userName.split(' ');
      const user: User = {
        id: userId,
        email: userEmail,
        firstName: firstName || '',
        lastName: lastName || '',
        role: userRole,
        department: localStorage.getItem('userDepartment') || '',
        managerName: localStorage.getItem('userManager') || undefined
      };
      this.currentUserSubject.next(user);
    }
  }

  login(credentials: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.apiUrl}/auth/login`, credentials)
      .pipe(
        map(response => {
          if (response.success) {
            this.setSession(response);
          }
          return response;
        }),
        catchError(error => {
          console.error('Login error:', error);
          let errorMessage = 'Login failed';
          
          if (error.status === 401) {
            errorMessage = 'Invalid email or password';
          } else if (error.status === 0) {
            errorMessage = 'Cannot connect to server. Please check if the backend is running.';
          } else if (error.error?.message) {
            errorMessage = error.error.message;
          }

          return of({
            success: false,
            token: '',
            user: {} as User,
            message: errorMessage
          });
        })
      );
  }

  private setSession(authResult: LoginResponse): void {
    localStorage.setItem('authToken', authResult.token);
    localStorage.setItem('userId', authResult.user.id); // Store user ID
    localStorage.setItem('userRole', authResult.user.role);
    localStorage.setItem('userName', `${authResult.user.firstName} ${authResult.user.lastName}`);
    localStorage.setItem('userEmail', authResult.user.email);
    localStorage.setItem('userDepartment', authResult.user.department);
    
    if (authResult.user.managerName) {
      localStorage.setItem('userManager', authResult.user.managerName);
    }

    this.currentUserSubject.next(authResult.user);

    const expiresAt = new Date().getTime() + (24 * 60 * 60 * 1000);
    localStorage.setItem('token_expires_at', expiresAt.toString());
  }

 logout(): void {
  console.log('Logout process started...');
  
  try {
    // Clear all authentication data
    const keysToRemove = [
      'authToken', 'userRole', 'userName', 'userEmail', 
      'userDepartment', 'userManager', 'token_expires_at'
    ];

    keysToRemove.forEach(key => localStorage.removeItem(key));
    this.currentUserSubject.next(null);

    // Navigate to login and reload
    this.router.navigate(['/login']).then(() => {
      window.location.reload();
    });

  } catch (error) {
    console.error('Error during logout:', error);
    window.location.href = '/login';
  }
}


  public isLoggedIn(): boolean {
    const token = this.getToken();
    if (!token) return false;

    const expiresAt = localStorage.getItem('token_expires_at');
    if (!expiresAt) return false;

    const isValid = new Date().getTime() < parseInt(expiresAt);
    if (!isValid) {
      this.logout();
    }
    
    return isValid;
  }

  public getToken(): string | null {
    return localStorage.getItem('authToken');
  }

  public getUserId(): string | null {
    return localStorage.getItem('userId');
  }

  public getCurrentUser(): User | null {
    return this.currentUserSubject.value;
  }

  public getUserRole(): string | null {
    return localStorage.getItem('userRole');
  }

  public getUserName(): string | null {
    return localStorage.getItem('userName');
  }

  public getUserEmail(): string | null {
    return localStorage.getItem('userEmail');
  }

  public getUserInitials(): string {
    const name = this.getUserName();
    if (!name) return '';
    const parts = name.split(' ');
    if (parts.length >= 2) {
      return (parts[0][0] + parts[1][0]).toUpperCase();
    }
    return name.substring(0, 2).toUpperCase();
  }

  public hasRole(role: string): boolean {
    const userRole = this.getUserRole();
    return userRole === role;
  }

  public hasAnyRole(roles: string[]): boolean {
    const userRole = this.getUserRole();
    return userRole ? roles.includes(userRole) : false;
  }

  public redirectToDashboard(): void {
    const role = this.getUserRole();
    switch (role?.toLowerCase()) {
      case 'admin':
        this.router.navigate(['/admin']);
        break;
      case 'manager':
        this.router.navigate(['/manager']);
        break;
      case 'travel admin':
        this.router.navigate(['/travel-admin']);
        break;
      case 'employee':
      default:
        this.router.navigate(['/employee']);
        break;
    }
  }
}
