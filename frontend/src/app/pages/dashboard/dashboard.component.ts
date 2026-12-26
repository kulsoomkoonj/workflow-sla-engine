import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { formatWhen, slaLabel } from '../../core/format';
import { DashboardMetrics } from '../../core/models';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly metrics = signal<DashboardMetrics | null>(null);
  readonly error = signal('');
  readonly formatWhen = formatWhen;
  readonly slaLabel = slaLabel;

  ngOnInit(): void {
    this.api.dashboard().subscribe({
      next: (metrics) => this.metrics.set(metrics),
      error: () => this.error.set('Unable to load dashboard metrics.')
    });
  }
}
