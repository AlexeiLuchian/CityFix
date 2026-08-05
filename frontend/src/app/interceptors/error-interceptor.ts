import { HttpErrorResponse, HttpInterceptorFn } from "@angular/common/http";
import { inject } from "@angular/core";
import { Router } from "@angular/router";
import { catchError, throwError } from "rxjs";

export const errorInterceptor: HttpInterceptorFn  = (req, next) => {
  const router = inject(Router);

  return next(req).pipe(
    catchError( (e: HttpErrorResponse) => {
      switch (e.status) {
        case 401:
          console.log("Teapa");
          localStorage.removeItem('userId');
          router.navigate(['/landing']);
          break; // unauthorized
      }

      return throwError( () => e); // still propagate so local handlers can react
    })
  );
};
