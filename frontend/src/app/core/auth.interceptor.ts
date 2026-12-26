import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const token = auth.token();
  const authorized = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` }, withCredentials: true })
    : req.clone({ withCredentials: true });

  return next(authorized).pipe(
    catchError((error: HttpErrorResponse) => {
      const isAuthCall = req.url.includes('/api/auth/login') || req.url.includes('/api/auth/refresh');
      if (error.status !== 401 || isAuthCall) {
        return throwError(() => error);
      }

      return from(auth.refresh()).pipe(
        switchMap((ok) => {
          if (!ok) {
            return throwError(() => error);
          }
          const retry = req.clone({
            setHeaders: { Authorization: `Bearer ${auth.token()}` },
            withCredentials: true
          });
          return next(retry);
        })
      );
    })
  );
};
