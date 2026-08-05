import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class ReportsService {
  private categoriesUrl = 'https://localhost:7294/api/categories';
  private apiUrl = 'https://localhost:7294/api/reports';

  constructor(private http: HttpClient) {}

  getCategories(): Observable<any[]> {
  return this.http.get<any[]>(this.categoriesUrl, { withCredentials: true });
}

  getReports(filters: any): Observable<any> {
    let params = new HttpParams();

    if (filters.category) params = params.set('category', filters.category);

    if (filters.status) params = params.set('status', filters.status);

    if (filters.location) params = params.set('location', filters.location);

    if (filters.keyword) params = params.set('keyword', filters.keyword);

    if (filters.sortBy) params = params.set('sortBy', filters.sortBy);

    params = params.set('page', filters.page);
    params = params.set('pageSize', filters.pageSize);

    return this.http.get<any>(this.apiUrl, { params, withCredentials: true });
  }

  createReport(report: any): Observable<any> {
    return this.http.post<any>(this.apiUrl, report, { withCredentials: true });
  }

  uploadImage(reportId: string, formData: FormData): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/${reportId}/image`, formData, {
      withCredentials: true,
    });
  }

  getReportById(id: string): Observable<any> {
    return this.http.get<any>(`${this.apiUrl}/${id}`, { withCredentials: true });
  }

  getHistory(id: string): Observable<any> {
    return this.http.get<any>(`${this.apiUrl}/${id}/history`, { withCredentials: true });
  }

  getImages(id: string): Observable<any> {
    return this.http.get<any>(`${this.apiUrl}/${id}/images`, { withCredentials: true });
  }

  duplicateReport(id: string): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/${id}/duplicate`, {}, { withCredentials: true });
  }

  getComments(id: string): Observable<any> {
    return this.http.get<any>(`${this.apiUrl}/${id}/comments`, { withCredentials: true });
  }

  addComment(reportId: string, content: string): Observable<any> {
    return this.http.post<any>(
      `${this.apiUrl}/${reportId}/comments`,
      { content, reportId },
      { withCredentials: true },
    );
  }

  changeStatus(reportId: string, status: string): Observable<any> {
    return this.http.post(
      `${this.apiUrl}/${reportId}/status`,
      { status },
      { withCredentials: true },
    );
  }

  deleteComment(reportId: string, commentId: string): Observable<any> {
    return this.http.delete(
      `${this.apiUrl}/${reportId}/comments/${commentId}`,
      { withCredentials: true },
    );
  }

 updateReport(id: string, report: any): Observable<any> {
  return this.http.put(`${this.apiUrl}/${id}`, report, {
    withCredentials: true,
    responseType: 'text'
  });
}

deleteReport(id: string): Observable<any> {
  return this.http.delete(`${this.apiUrl}/${id}`, {
    withCredentials: true,
    responseType: 'text'
  });
}

deleteImage(imageId: string): Observable<any> {
  return this.http.delete(`${this.apiUrl}/${imageId}/image`, {
    withCredentials: true,
    responseType: 'text'
  });
}
}
