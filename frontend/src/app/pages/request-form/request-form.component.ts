import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { RequestPriority, Template } from '../../core/models';

@Component({
  selector: 'app-request-form',
  imports: [ReactiveFormsModule],
  templateUrl: './request-form.component.html',
  styleUrl: './request-form.component.scss'
})
export class RequestFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  readonly templates = signal<Template[]>([]);
  readonly error = signal('');
  readonly priorities: RequestPriority[] = ['Low', 'Normal', 'High', 'Critical'];
  readonly form = this.fb.nonNullable.group({
    templateId: ['', Validators.required],
    title: ['', [Validators.required, Validators.maxLength(160)]],
    description: ['', Validators.required],
    businessJustification: ['', Validators.required],
    priority: this.fb.nonNullable.control<RequestPriority>('Normal'),
    amount: this.fb.control<number | null>(null),
    costCenter: [''],
    submitImmediately: [true]
  });

  ngOnInit(): void {
    this.api.templates().subscribe((templates) => {
      this.templates.set(templates);
      if (templates[0]) {
        this.form.controls.templateId.setValue(templates[0].id);
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.api.createRequest({
      ...value,
      amount: value.amount,
      costCenter: value.costCenter || null
    }).subscribe({
      next: (created) => void this.router.navigate(['/requests', created.id]),
      error: () => this.error.set('The request could not be created.')
    });
  }
}
