import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, retry, timeout } from 'rxjs/operators';
import { environment } from '../../environments/environment';

export interface ChatRequest {
  message: string;
}

export interface ChatResponse {
  response: string; // Backend returns "response", not "reply"
}

@Injectable({
  providedIn: 'root'
})
export class ChatService {
  private apiUrl = `${environment.apiUrl}/Chat`; // Backend endpoint

  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
      'Accept': 'application/json'
    })
  };

  constructor(private http: HttpClient) { }

  sendMessage(message: string): Observable<ChatResponse> {
    const payload: ChatRequest = { 
      message: message.trim()
    };

    return this.http.post<ChatResponse>(this.apiUrl, payload, this.httpOptions)
      .pipe(
        timeout(30000), // 30 second timeout
        retry(2), // Retry failed requests twice
        catchError(this.handleError.bind(this))
      );
  }

  private handleError(error: HttpErrorResponse): Observable<never> {
    let errorMessage = 'An unexpected error occurred';

    if (error.error instanceof ErrorEvent) {
      // Client-side error
      errorMessage = `Network error: ${error.error.message}`;
    } else {
      // Server-side error
      switch (error.status) {
        case 0:
          errorMessage = 'Unable to connect to the chat service';
          break;
        case 400:
          errorMessage = 'Invalid message format';
          break;
        case 500:
          errorMessage = 'Chat service temporarily unavailable';
          break;
        default:
          errorMessage = `Service error (${error.status}): ${error.message}`;
      }
    }

    console.error('ChatService error:', error);
    return throwError(() => new Error(errorMessage));
  }
}