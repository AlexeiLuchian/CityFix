import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class UsersService {
  private apiUrl = 'https://localhost:7294/api/users';

  constructor(private http: HttpClient) {}

  getUserById(userId: string): Observable<any> {
    const params = new HttpParams().set('userId', userId);
    return this.http.get<any>(`${this.apiUrl}/me`, { params, withCredentials: true });
  }

  getAllUsers(): Observable<any[]> {
    return this.http.get<any[]>(this.apiUrl, { withCredentials: true });
  }

  setAdmin(userId: string, isAdmin: boolean): Observable<any> {
    return this.http.put(`${this.apiUrl}/${userId}/admin`, { isAdmin }, { withCredentials: true });
  }

  deleteUser(userId: string): Observable<any> {
    return this.http.delete(`${this.apiUrl}/${userId}`, { withCredentials: true });
  }
}
