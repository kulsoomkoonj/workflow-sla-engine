import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { formatWhen, slaLabel } from '../../core/format';
import { RequestListItem, RequestStatus } from '../../core/models';

@Component({
  selector: 'app-requests',
  imports: [RouterLink, FormsModule],
  templateUrl: './requests.component.html',
  styleUrl: './requests.component.scss'
})
export class RequestsComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly items = signal<RequestListItem[]>([]);
  readonly total = signal(0);
  readonly search = signal('');
  readonly status = signal<RequestStatus | ''>('');
  readonly formatWhen = formatWhen;
  readonly slaLabel = slaLabel;
  readonly statuses: Array<RequestStatus | ''> = ['', 'Draft', 'InProgress', 'ChangesRequested', 'Approved', 'Rejected', 'Cancelled'];

  ngOnInit(): void {
    this.reload();
  }

  reload(): void {
    this.api.requests(this.status(), this.search()).subscribe((result) => {
      this.items.set(result.items);
      this.total.set(result.total);
    });
  }
}
