import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { environment } from '../../environments/environment';

export interface ManagerRequest {
  id: number;
  projectName: string;
  reason: string;
  bookingType: string;
  flightType?: string;
  flightDate?: Date;
  checkinDate?: Date;
  daysOfStay?: number;
  status: string;
  comments?: string;
  createdAt: Date;
  assignedToManagerAt?: Date;
  employeeName: string;
  employeeEmail: string;
  employeeDepartment: string;
  employeeId: string;
  documents: any[];
}

export interface ManagerStats {
  pendingRequests: number;
  approvedRequests: number;
  returnedRequests: number;
  totalRequests: number;
}

export interface ManagerActionRequest {
  Comments: string;
}

export interface ManagerActionResponse {
  success: boolean;
  message: string;
  errors?: string[];
}

@Injectable({
  providedIn: 'root'
})
export class ManagerService {
  private readonly apiUrl = `${environment.apiUrl}/manager`;

  constructor(private http: HttpClient) {}

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('authToken');
    return new HttpHeaders({
      'Content-Type': 'application/json',
      'Authorization': `Bearer ${token}`
    });
  }

  getAssignedRequests(): Observable<ManagerRequest[]> {
    return this.http.get<ManagerRequest[]>(`${this.apiUrl}/assigned-requests`, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to load assigned requests:', error);
          return of([]);
        })
      );
  }

  getReturnedRequests(): Observable<ManagerRequest[]> {
    return this.http.get<ManagerRequest[]>(`${this.apiUrl}/returned-requests`, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to load returned requests:', error);
          return of([]);
        })
      );
  }

  getDashboardStats(): Observable<ManagerStats> {
    return this.http.get<ManagerStats>(`${this.apiUrl}/dashboard-stats`, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to load dashboard stats:', error);
          return of({
            pendingRequests: 0,
            approvedRequests: 0,
            returnedRequests: 0,
            totalRequests: 0
          });
        })
      );
  }

  getRequestDetails(id: number): Observable<ManagerRequest | null> {
    return this.http.get<ManagerRequest>(`${this.apiUrl}/requests/${id}`, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to load request details:', error);
          return of(null);
        })
      );
  }

  approveRequest(id: number, comments: string): Observable<ManagerActionResponse> {
    const request: ManagerActionRequest = { Comments: comments };
    return this.http.post<ManagerActionResponse>(`${this.apiUrl}/requests/${id}/approve`, request, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to approve request:', error);
          return of({
            success: false,
            message: 'Failed to approve request',
            errors: [error.message || 'Unknown error']
          });
        })
      );
  }

  disapproveRequest(id: number, comments: string): Observable<ManagerActionResponse> {
    const request: ManagerActionRequest = { Comments: comments };
    return this.http.post<ManagerActionResponse>(`${this.apiUrl}/requests/${id}/disapprove`, request, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to disapprove request:', error);
          return of({
            success: false,
            message: 'Failed to disapprove request',
            errors: [error.message || 'Unknown error']
          });
        })
      );
  }

  returnToEmployee(id: number, comments: string): Observable<ManagerActionResponse> {
    const request: ManagerActionRequest = { Comments: comments };
    return this.http.post<ManagerActionResponse>(`${this.apiUrl}/requests/${id}/return-to-employee`, request, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to return request to employee:', error);
          return of({
            success: false,
            message: 'Failed to return request to employee',
            errors: [error.message || 'Unknown error']
          });
        })
      );
  }

  getRequestHistory(): Observable<ManagerRequest[]> {
    return this.http.get<ManagerRequest[]>(`${this.apiUrl}/request-history`, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to load request history:', error);
          return of([]);
        })
      );
  }
}
