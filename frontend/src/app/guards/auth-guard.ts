import { inject, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { CanActivateFn, Router } from '@angular/router';

function isLoggedIn(): boolean {
  return !!localStorage.getItem('userId');
}

// Pentru paginile care cer autentificare
export const authGuard: CanActivateFn = () => {
  const router = inject(Router);
  const platformId = inject(PLATFORM_ID);

  if (!isPlatformBrowser(platformId)) return true;   // pe server nu există localStorage

  if (isLoggedIn()) return true;

  router.navigate(['/landing']);
  return false;
};

// Pentru landing - doar cei NElogați
export const guestGuard: CanActivateFn = () => {
  const router = inject(Router);
  const platformId = inject(PLATFORM_ID);

  if (!isPlatformBrowser(platformId)) return true;

  if (isLoggedIn()) {
    router.navigate(['/dashboard']);
    return false;
  }

  return true;
};