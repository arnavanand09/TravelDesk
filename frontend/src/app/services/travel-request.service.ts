import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { environment } from '../../environments/environment';
import { DocumentDto, BookingDocumentDto } from '../shared/dtos'; // Import shared DTOs

export interface TravelRequest {
  id: number;
  projectName: string;
  reason: string;
  bookingType: string;
  flightType?: string;
  aadharCard?: string;
  flightDate?: Date;
  passportNumber?: string;
  checkinDate?: Date;
  daysOfStay?: number;
  mealRequired?: boolean;
  mealPreference?: string;
  status: string;
  comments?: string;
  approvedBy?: string;
  approvedAt?: Date;
  createdAt: Date;
  // Added missing properties
  managerComments?: string;
  travelAdminComments?: string;
  documents: DocumentDto[]; // Use DocumentDto
  bookingDocuments: BookingDocumentDto[]; // Use BookingDocumentDto
}

export interface CreateTravelRequest {
  projectName: string;
  reason: string;
  bookingType: string;
  flightType?: string;
  aadharCard?: string;
  flightDate?: Date;
  passportNumber?: string;
  checkinDate?: Date;
  daysOfStay?: number;
  mealRequired?: boolean; // ← Change to boolean
  mealPreference?: string;
}


export interface TravelRequestResponse {
  success: boolean;
  message: string;
  travelRequest?: TravelRequest;
  errors?: string[];
}

@Injectable({
  providedIn: 'root'
})
export class TravelRequestService {
  private readonly apiUrl = `${environment.apiUrl}/travelrequests`;

  constructor(private http: HttpClient) {}

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('authToken');
    return new HttpHeaders({
      'Content-Type': 'application/json',
      'Authorization': `Bearer ${token}`
    });
  }

  getMyRequests(): Observable<TravelRequest[]> {
    return this.http.get<TravelRequest[]>(`${this.apiUrl}/my-requests`, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to load travel requests:', error);
          return of([]);
        })
      );
  }

createRequest(request: CreateTravelRequest): Observable<TravelRequestResponse> {
  const token = localStorage.getItem('authToken');
  console.log('Auth token:', token ? 'Present' : 'Missing');
  console.log('Raw request data:', request);

  if (!token) {
    console.error('No auth token found!');
    return of({
      success: false,
      message: 'Authentication token missing. Please log in again.',
      errors: ['No authentication token found']
    });
  }

  // Transform the request to match backend expectations
  const backendRequest = {
    projectName: request.projectName,
    reason: request.reason,
    bookingType: this.capitalizeBookingType(request.bookingType),
    flightType: request.flightType ? this.capitalizeFlightType(request.flightType) : null,
    aadharCard: request.aadharCard || null,
    flightDate: request.flightDate ? request.flightDate : null,
    passportNumber: request.passportNumber || null,
    checkinDate: request.checkinDate ? request.checkinDate : null,
    daysOfStay: request.daysOfStay || null,
    // ENSURE PROPER BOOLEAN CONVERSION
    mealRequired: request.mealRequired === true ? true : request.mealRequired === false ? false : null,
    mealPreference: request.mealPreference || null
  };

  console.log('Sending request data:', backendRequest);
  console.log('mealRequired type:', typeof backendRequest.mealRequired, 'value:', backendRequest.mealRequired);

  return this.http.post<TravelRequestResponse>(this.apiUrl, backendRequest, { 
    headers: this.getHeaders() 
  }).pipe(
    catchError(error => {
      console.error('Full HTTP Error:', error);
      console.error('Error status:', error.status);
      console.error('Error response body:', error.error);
      
      let errorMessage = 'Failed to create travel request';
      let errors: string[] = [];

      if (error.error) {
        if (error.error.message) {
          errorMessage = error.error.message;
        }
        if (error.error.errors) {
          const validationErrors = Object.entries(error.error.errors)
            .map(([field, messages]) => `${field}: ${(messages as string[]).join(', ')}`)
          errors = validationErrors;
          errorMessage = 'Validation failed';
        }
      }

      console.error('Processed error message:', errorMessage);
      console.error('Processed errors:', errors);

      return of({
        success: false,
        message: errorMessage,
        errors: errors
      });
    })
  );
}



  private capitalizeBookingType(type: string): string {
    switch (type.toLowerCase()) {
      case 'air': return 'Air';
      case 'hotel': return 'Hotel';
      case 'both': return 'Both';
      default: return type;
    }
  }

  private capitalizeFlightType(type: string): string {
    switch (type.toLowerCase()) {
      case 'domestic': return 'Domestic';
      case 'international': return 'International';
      default: return type;
    }
  }

  getRequest(id: number): Observable<TravelRequest | null> {
    return this.http.get<TravelRequest>(`${this.apiUrl}/${id}`, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to load travel request:', error);
          return of(null);
        })
      );
  }

  updateRequest(id: number, request: CreateTravelRequest): Observable<boolean> {
    return this.http.put<any>(`${this.apiUrl}/${id}`, request, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to update travel request:', error);
          return of(false);
        })
      );
  }

  cancelRequest(id: number): Observable<boolean> {
    return this.http.post<any>(`${this.apiUrl}/${id}/cancel`, {}, { headers: this.getHeaders() })
      .pipe(
        catchError(error => {
          console.error('Failed to cancel travel request:', error);
          return of(false);
        })
      );
  }

  uploadDocument(requestId: number, file: File): Observable<ActionResponse> {
    const formData = new FormData();
    formData.append('file', file, file.name);

    const token = localStorage.getItem('authToken');
    const headers = new HttpHeaders({
      'Authorization': `Bearer ${token}`
    });

    return this.http.post<ActionResponse>(`${this.apiUrl}/${requestId}/upload-document`, formData, { headers: headers });
  }
}

export interface ActionResponse {
  success: boolean;
  message: string;
}
