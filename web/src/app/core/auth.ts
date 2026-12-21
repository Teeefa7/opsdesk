import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { tap } from 'rxjs';
import { Session } from './models';

const KEY = 'opsdesk.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  readonly session = signal<Session | null>(JSON.parse(localStorage.getItem(KEY) ?? 'null'));
  readonly role = computed(() => this.session()?.roles[0] ?? '');
  readonly canEdit = computed(() => ['Admin', 'Manager'].includes(this.role()));
  readonly isAdmin = computed(() => this.role() === 'Admin');

  login(email: string, password: string) {
    return this.http.post<Session>('/api/auth/login', { email, password }).pipe(
      tap(s => { localStorage.setItem(KEY, JSON.stringify(s)); this.session.set(s); }));
  }
  logout() { localStorage.removeItem(KEY); this.session.set(null); }
}

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).session()?.token;
  return next(token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req);
};

export const authGuard: CanActivateFn = () =>
  inject(AuthService).session() ? true : inject(Router).createUrlTree(['/login']);

export const roleGuard = (...roles: string[]): CanActivateFn => () =>
  roles.includes(inject(AuthService).role()) ? true : inject(Router).createUrlTree(['/']);
