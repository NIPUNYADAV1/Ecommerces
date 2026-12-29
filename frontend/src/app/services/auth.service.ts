import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthResponse } from './models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<AuthResponse | null>(this.readSession());
  readonly currentUser = this.session.asReadonly();
  readonly isLoggedIn = computed(() => this.session() !== null);
  readonly isAdmin = computed(() => this.session()?.role === 'Admin');
  readonly isSeller = computed(() => this.session()?.role === 'Seller');
  readonly displayName = computed(() => {
    const user = this.session();
    return user?.name?.trim() || user?.email.split('@')[0] || '';
  });
  readonly initials = computed(() => this.displayName().slice(0, 1).toUpperCase());

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/auth/login`, { email, password })
      .pipe(tap(response => this.saveSession(response)));
  }

  register(name: string, email: string, password: string, role: 'Customer' | 'Seller'): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/auth/register`, { name, email, password, role })
      .pipe(tap(response => this.saveSession(response)));
  }

  logout(): void {
    localStorage.removeItem('store-session');
    this.session.set(null);
  }

  token(): string | null {
    return this.session()?.token ?? null;
  }

  private saveSession(response: AuthResponse): void {
    localStorage.setItem('store-session', JSON.stringify(response));
    this.session.set(response);
  }

  private readSession(): AuthResponse | null {
    if (typeof localStorage === 'undefined') return null;
    const raw = localStorage.getItem('store-session');
    if (!raw) return null;
    try {
      const session = JSON.parse(raw) as AuthResponse;
      if (new Date(session.expiresAt).getTime() <= Date.now()) {
        localStorage.removeItem('store-session');
        return null;
      }
      return session;
    } catch {
      localStorage.removeItem('store-session');
      return null;
    }
  }
}
