import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss'
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly error = signal('');
  readonly busy = signal(false);
  readonly form = this.fb.nonNullable.group({
    userName: ['admin', Validators.required],
    password: ['Admin123!', Validators.required]
  });

  readonly demos = [
    { userName: 'admin', password: 'Admin123!', role: 'Admin' },
    { userName: 'approver', password: 'Approver123!', role: 'Approver' },
    { userName: 'requester', password: 'Requester123!', role: 'Requester' }
  ];

  fill(userName: string, password: string): void {
    this.form.setValue({ userName, password });
  }

  async submit(): Promise<void> {
    if (this.form.invalid) {
      return;
    }
    this.busy.set(true);
    this.error.set('');
    try {
      await this.auth.login(this.form.controls.userName.value, this.form.controls.password.value);
      await this.router.navigateByUrl('/dashboard');
    } catch {
      this.error.set('Invalid username or password.');
    } finally {
      this.busy.set(false);
    }
  }
}
