// src/app/services/current-user.service.ts
import { Injectable } from '@angular/core';
import { Observable, of } from 'rxjs';
import { tap } from 'rxjs/operators';
import { UsersService } from '../users';

@Injectable({ providedIn: 'root' })
export class CurrentUserService {
  private cachedUser: any = null;

  getUser(): Observable<any> {
    if (this.cachedUser) {
      return of(this.cachedUser); // return cached, no network call
    }

    const userId = localStorage.getItem('userId');
    if (!userId) return of(null);

    return this.usersService.getUserById(userId).pipe(
      tap(user => this.cachedUser = user)
    );
  }

  clearCache(): void {
    this.cachedUser = null; // call this on logout
  }

  constructor(private usersService: UsersService) {}
}
