import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root' 
})
export class AuthService {
  
  private apiUrl = 'https://localhost:7294/api/auth'; 

  constructor(private http: HttpClient) { }

  login(credentials: any): Observable<any> {
    // POST to https://localhost:7294/api/auth/login
    return this.http.post(`${this.apiUrl}/login`, credentials, { withCredentials: true });
  }

  register(userData: any): Observable<any> {
    // POST to https://localhost:7294/api/auth/register
    return this.http.post(`${this.apiUrl}/register`, userData, { responseType: 'text' }); 
  }

  logout(): Observable<any> {
    return this.http.post(`${this.apiUrl}/logout`, {}, {
      withCredentials: true 
    });
  }

  forgotPassword(email: string): Observable<any> {
    return this.http.post(`${this.apiUrl}/forgotPassword`, { email });
  }

  resetPassword(data: { email: string; token: string; newPassword: string }): Observable<any> {
    return this.http.post(`${this.apiUrl}/resetPassword`, data);
  }
}
