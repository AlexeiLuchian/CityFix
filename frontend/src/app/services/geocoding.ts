import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map, catchError, of } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class GeocodingService {
  private readonly url = 'https://nominatim.openstreetmap.org/reverse';

  constructor(private http: HttpClient) {}

  reverse(lat: number, lng: number): Observable<string> {
    const params = {
      lat: lat.toString(),
      lon: lng.toString(),
      format: 'json',
      zoom: '18',
      addressdetails: '1'
    };

    return this.http.get<any>(this.url, { params }).pipe(
      map(response => this.toShortAddress(response)),
      catchError(() => of(''))
    );
  }

  private toShortAddress(response: any): string {
    const a = response?.address;
    if (!a) return response?.display_name ?? '';

    const street = [a.house_number, a.road ?? a.pedestrian ?? a.footway]
      .filter(Boolean)
      .join(' ');
    const area = a.quarter ?? a.suburb ?? a.neighbourhood ?? '';
    const city = a.city ?? a.town ?? a.village ?? '';

    const short = [street, area, city].filter(Boolean).join(', ');
    return short || response?.display_name || '';
  }
}