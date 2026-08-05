import { inject, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { CanActivateFn, Router } from '@angular/router';
import { map, catchError, of } from 'rxjs';

import { CurrentUserService } from '../services/currentUser/currentUserService ';

// Pentru pagina de admin - doar utilizatorii cu rol de admin
export const adminGuard: CanActivateFn = () => {
  const router = inject(Router);
  const platformId = inject(PLATFORM_ID);
  const currentUser = inject(CurrentUserService);

  if (!isPlatformBrowser(platformId)) return true;

  if (!localStorage.getItem('userId')) {
    router.navigate(['/landing']);
    return false;
  }

  return currentUser.getUser().pipe(
    map((user) => {
      if (user?.isAdmin) return true;
      router.navigate(['/dashboard']);
      return false;
    }),
    catchError(() => {
      router.navigate(['/dashboard']);
      return of(false);
    })
  );
};
