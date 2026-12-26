import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LoginComponent } from './login.component';
import { AuthService } from '../../core/auth.service';

describe('LoginComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { login: async () => undefined } }
      ]
    }).compileComponents();
  });

  it('shows local demo account hints', () => {
    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('admin');
    expect(text).toContain('approver');
    expect(text).toContain('requester');
    expect(text).toContain('Admin123!');
  });

  it('fills the form from a demo account chip', () => {
    const fixture = TestBed.createComponent(LoginComponent);
    const component = fixture.componentInstance;
    component.fill('requester', 'Requester123!');
    expect(component.form.controls.userName.value).toBe('requester');
    expect(component.form.controls.password.value).toBe('Requester123!');
  });
});
