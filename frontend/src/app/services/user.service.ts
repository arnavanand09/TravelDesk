import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { environment } from '../../environments/environment';

export interface CreateUserRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  department: string;
  role: string;
  ManagerName?: string;
  IsActive?: boolean;
}

export interface CreateUserResponse {
  success: boolean;
  message: string;
  user?: any;
}

export interface UserDto {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  role: string;
  department: string;
  manager: string;      // <- Add this property
  status: 'Active' | 'Inactive';
}

@Injectable({
  providedIn: 'root'
})
export class UserService {
  private readonly apiUrl = environment.apiUrl; // Update with your API URL

  constructor(private http: HttpClient) {}

  getAllUsers(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>(`${this.apiUrl}/users`)
      .pipe(
        catchError(error => {
          console.error('Failed to load users from backend:', error);
          // Return empty array to trigger fallback
          return of([]);
        })
      );
  }

  createUser(userData: CreateUserRequest): Observable<CreateUserResponse> {
    return this.http.post<CreateUserResponse>(`${this.apiUrl}/users`, userData)
      .pipe(
        catchError(error => {
          console.error('Failed to create user:', error);
          // Propagate the error response from the backend
          return of(error.error); // Assuming error.error contains the CreateUserResponseDto
        })
      );
  }

  updateUser(userId: string, userData: Partial<UserDto>): Observable<boolean> {
    return this.http.put<boolean>(`${this.apiUrl}/users/${userId}`, userData)
      .pipe(
        catchError(error => {
          console.error('Failed to update user:', error);
          return of(false);
        })
      );
  }

  deleteUser(userId: string): Observable<boolean> {
    return this.http.post<boolean>(`${this.apiUrl}/users/${userId}/deactivate`, {}) // Send an empty object as body for POST
      .pipe(
        catchError(error => {
          console.error('Failed to deactivate user:', error); // Changed log message
          return of(false);
        })
      );
  }

  getManagers(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>(`${this.apiUrl}/users/managers`)
      .pipe(
        catchError(error => {
          console.error('Failed to load managers from backend:', error);
          return of([]);
        })
      );
  }

  getManagersByDepartment(departmentName: string): Observable<UserDto[]> {
    return this.http.get<UserDto[]>(`${this.apiUrl}/users/managers/by-department/${departmentName}`)
      .pipe(
        catchError(error => {
          console.error(`Failed to load managers for department ${departmentName}:`, error);
          return of([]);
        })
      );
  }
}
