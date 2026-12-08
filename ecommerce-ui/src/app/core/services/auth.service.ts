import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';

import { API_BASE_URL } from './api-config.service';

import {
  AuthUser,
  LoginRequest,
  LoginResponse,
  RegisterRequest,
  RegisterResponse
} from '../models/auth.models';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly tokenKey = 'ecommerce_access_token';
  private readonly userKey = 'ecommerce_current_user';

  private readonly currentUserSubject =
    new BehaviorSubject<AuthUser | null>(this.getStoredUser());

  readonly currentUser$ = this.currentUserSubject.asObservable();

  constructor(private http: HttpClient) {}

  get currentUser(): AuthUser | null {
    return this.currentUserSubject.value;
  }

  get accessToken(): string | null {
    return this.getStoredToken();
  }

  get isAuthenticated(): boolean {
    return !!this.getStoredToken() && !!this.currentUser;
  }

  register(request: RegisterRequest): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>(
      `${API_BASE_URL}/auth/register`,
      request
    );
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${API_BASE_URL}/auth/login`, request)
      .pipe(
        tap(response => this.saveSession(response))
      );
  }

  logout(): void {
    if (typeof sessionStorage !== 'undefined') {
      sessionStorage.removeItem(this.tokenKey);
      sessionStorage.removeItem(this.userKey);
    }

    this.currentUserSubject.next(null);
  }

  private saveSession(response: LoginResponse): void {
    const user: AuthUser = {
      userId: response.userId,
      fullName: response.fullName,
      email: response.email,
      role: response.role
    };

    if (typeof sessionStorage !== 'undefined') {
      sessionStorage.setItem(this.tokenKey, response.accessToken);
      sessionStorage.setItem(this.userKey, JSON.stringify(user));
    }

    this.currentUserSubject.next(user);
  }

  private getStoredToken(): string | null {
    if (typeof sessionStorage === 'undefined') {
      return null;
    }

    const token = sessionStorage.getItem(this.tokenKey);

    if (!token) {
      return null;
    }

    return token;
  }

  private getStoredUser(): AuthUser | null {
    if (typeof sessionStorage === 'undefined') {
      return null;
    }

    const storedUser = sessionStorage.getItem(this.userKey);

    if (!storedUser) {
      return null;
    }

    try {
      return JSON.parse(storedUser) as AuthUser;
    } catch {
      sessionStorage.removeItem(this.userKey);
      sessionStorage.removeItem(this.tokenKey);
      return null;
    }
  }
}
