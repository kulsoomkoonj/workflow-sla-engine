import { Component, OnInit, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { UpsertStage } from '../../core/models';

@Component({
  selector: 'app-template-editor',
  imports: [ReactiveFormsModule],
  templateUrl: './template-editor.component.html',
  styleUrl: './template-editor.component.scss'
})
export class TemplateEditorComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly error = signal('');
  readonly templateId = signal<string | null>(null);
  readonly roles = ['Approver', 'Admin'];
  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    description: ['', Validators.required],
    category: ['', Validators.required],
    stages: this.fb.array([this.stageGroup()])
  });

  get stages(): FormArray {
    return this.form.controls.stages;
  }

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id || id === 'new') {
      return;
    }
    this.templateId.set(id);
    this.api.template(id).subscribe((template) => {
      this.form.patchValue({
        name: template.name,
        description: template.description,
        category: template.category
      });
      this.stages.clear();
      for (const stage of template.stages) {
        this.stages.push(this.stageGroup(stage));
      }
    });
  }

  addStage(): void {
    this.stages.push(this.stageGroup());
  }

  removeStage(index: number): void {
    if (this.stages.length > 1) {
      this.stages.removeAt(index);
    }
  }

  move(index: number, direction: -1 | 1): void {
    const target = index + direction;
    if (target < 0 || target >= this.stages.length) {
      return;
    }
    const current = this.stages.at(index);
    this.stages.removeAt(index);
    this.stages.insert(target, current);
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const payload = this.form.getRawValue();
    const request = this.templateId()
      ? this.api.updateTemplate(this.templateId()!, payload)
      : this.api.createTemplate(payload);
    request.subscribe({
      next: () => void this.router.navigateByUrl('/templates'),
      error: () => this.error.set('The template could not be saved.')
    });
  }

  private stageGroup(stage?: Partial<UpsertStage>) {
    return this.fb.nonNullable.group({
      name: [stage?.name ?? '', Validators.required],
      instructions: [stage?.instructions ?? ''],
      requiredRole: [stage?.requiredRole ?? 'Approver', Validators.required],
      slaHours: [stage?.slaHours ?? 24, [Validators.required, Validators.min(1), Validators.max(720)]]
    });
  }
}
