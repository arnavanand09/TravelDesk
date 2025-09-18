import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { DocumentDto, BookingDocumentDto, TravelAdminRequestDto } from '../shared/dtos';

export interface TravelAdminDashboardStats {
  unassignedRequests: number;
  assignedRequests: number;
  inProgressRequests: number;
  completedRequests: number;
  totalRequests: number;
}

export interface ActionDto {
  comments: string;
}

export interface ActionResponse {
  success: boolean;
  message: string;
  errors: string[];
}

export interface UploadDocumentDto {
  documentType: string;
  comments?: string;
}

@Injectable({
  providedIn: 'root'
})
export class TravelAdminService {
  private apiUrl = `${environment.apiUrl}/TravelAdmin`; // Update with your API URL
  
  constructor(private http: HttpClient) {}

  private getHttpOptions() {
    const token = localStorage.getItem('authToken');
    return {
      headers: new HttpHeaders({
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
      })
    };
  }

  private getHttpOptionsForFormData() {
    const token = localStorage.getItem('authToken');
    return {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`
      })
    };
  }

  // Get unassigned requests (approved by manager, waiting for travel admin)
  getUnassignedRequests(): Observable<TravelAdminRequestDto[]> {
    return this.http.get<TravelAdminRequestDto[]>(`${this.apiUrl}/unassigned-requests`, this.getHttpOptions());
  }

  // Get my assigned requests
  getMyRequests(): Observable<TravelAdminRequestDto[]> {
    return this.http.get<TravelAdminRequestDto[]>(`${this.apiUrl}/my-requests`, this.getHttpOptions());
  }

  // Get dashboard statistics
  getDashboardStats(): Observable<TravelAdminDashboardStats> {
    return this.http.get<TravelAdminDashboardStats>(`${this.apiUrl}/dashboard-stats`, this.getHttpOptions());
  }

  // Take a request (assign to myself)
  takeRequest(requestId: number, comments: string): Observable<ActionResponse> {
    const data: ActionDto = { comments };
    return this.http.post<ActionResponse>(`${this.apiUrl}/requests/${requestId}/take`, data, this.getHttpOptions());
  }

  // Upload booking document
  uploadDocument(requestId: number, file: File, documentType: string, comments?: string): Observable<ActionResponse> {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('DocumentType', documentType);
    if (comments) {
      formData.append('Comments', comments);
    }

    return this.http.post<ActionResponse>(
      `${this.apiUrl}/requests/${requestId}/upload-document`, 
      formData, 
      this.getHttpOptionsForFormData()
    );
  }

  // Return to manager
  returnToManager(requestId: number, comments: string): Observable<ActionResponse> {
    const data: ActionDto = { comments };
    console.log('Sending return to manager request:', {
      url: `${this.apiUrl}/requests/${requestId}/return-to-manager`,
      data: data,
      headers: this.getHttpOptions().headers
    });
    return this.http.post<ActionResponse>(`${this.apiUrl}/requests/${requestId}/return-to-manager`, data, this.getHttpOptions());
  }

  // Return to employee
  returnToEmployee(requestId: number, comments: string): Observable<ActionResponse> {
    const data: ActionDto = { comments };
    return this.http.post<ActionResponse>(`${this.apiUrl}/requests/${requestId}/return-to-employee`, data, this.getHttpOptions());
  }

  // Complete request
  completeRequest(requestId: number, comments: string): Observable<ActionResponse> {
    const data: ActionDto = { comments };
    return this.http.post<ActionResponse>(`${this.apiUrl}/requests/${requestId}/complete`, data, this.getHttpOptions());
  }

  // Get request details
  getRequestDetails(requestId: number): Observable<TravelAdminRequestDto> {
    return this.http.get<TravelAdminRequestDto>(`${this.apiUrl}/request-details/${requestId}`, this.getHttpOptions());
  }

  // Get history requests
  getHistoryRequests(): Observable<TravelAdminRequestDto[]> {
    return this.http.get<TravelAdminRequestDto[]>(`${this.apiUrl}/history-requests`, this.getHttpOptions());
  }
}
