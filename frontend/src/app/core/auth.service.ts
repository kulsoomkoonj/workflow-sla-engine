import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthResponse, UserProfile } from './models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly accessToken = signal<string | null>(null);
  readonly user = signal<UserProfile | null>(null);
  readonly ready = signal(false);
  readonly isAuthenticated = computed(() => this.user() !== null);

  token(): string | null {
    return this.accessToken();
  }

  hasRole(role: string): boolean {
    return this.user()?.roles.includes(role) ?? false;
  }

  hasAnyRole(roles: string[]): boolean {
    return roles.some((role) => this.hasRole(role));
  }

  async restoreSession(): Promise<void> {
    try {
      const refreshed = await firstValueFrom(
        this.http.post<AuthResponse>('/api/auth/refresh', {}, { withCredentials: true })
      );
      this.apply(refreshed);
    } catch {
      this.clear();
    } finally {
      this.ready.set(true);
    }
  }

  async login(userName: string, password: string): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<AuthResponse>('/api/auth/login', { userName, password }, { withCredentials: true })
    );
    this.apply(response);
  }

  async refresh(): Promise<boolean> {
    try {
      const response = await firstValueFrom(
        this.http.post<AuthResponse>('/api/auth/refresh', {}, { withCredentials: true })
      );
      this.apply(response);
      return true;
    } catch {
      this.clear();
      return false;
    }
  }

  async logout(): Promise<void> {
    try {
      await firstValueFrom(this.http.post('/api/auth/logout', {}, { withCredentials: true }));
    } catch {
      // Session may already be gone.
    }
    this.clear();
    await this.router.navigateByUrl('/login');
  }

  private apply(response: AuthResponse): void {
    this.accessToken.set(response.accessToken);
    this.user.set(response.user);
  }

  private clear(): void {
    this.accessToken.set(null);
    this.user.set(null);
  }
}
