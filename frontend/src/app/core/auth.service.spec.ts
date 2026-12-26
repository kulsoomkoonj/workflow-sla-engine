import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('stores the access token and profile after login', async () => {
    const pending = service.login('admin', 'Admin123!');
    const req = http.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    req.flush({
      accessToken: 'token-1',
      expiresAt: new Date().toISOString(),
      user: { id: '1', userName: 'admin', email: 'admin@workflow.local', displayName: 'Amina Rahman', roles: ['Admin'] }
    });
    await pending;
    expect(service.token()).toBe('token-1');
    expect(service.hasRole('Admin')).toBeTrue();
    expect(service.isAuthenticated()).toBeTrue();
  });
});
