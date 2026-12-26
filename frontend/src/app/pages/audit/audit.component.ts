import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { formatWhen } from '../../core/format';
import { AuditEvent } from '../../core/models';

@Component({
  selector: 'app-audit',
  imports: [FormsModule],
  templateUrl: './audit.component.html',
  styleUrl: './audit.component.scss'
})
export class AuditComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly items = signal<AuditEvent[]>([]);
  readonly total = signal(0);
  readonly search = signal('');
  readonly formatWhen = formatWhen;

  ngOnInit(): void {
    this.reload();
  }

  reload(): void {
    this.api.audit(this.search()).subscribe((result) => {
      this.items.set(result.items);
      this.total.set(result.total);
    });
  }
}
