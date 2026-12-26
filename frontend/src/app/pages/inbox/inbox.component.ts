import { Component, OnInit, effect, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { formatWhen, slaLabel } from '../../core/format';
import { InboxItem } from '../../core/models';
import { RealtimeService } from '../../core/realtime.service';

@Component({
  selector: 'app-inbox',
  imports: [RouterLink],
  templateUrl: './inbox.component.html'
})
export class InboxComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly realtime = inject(RealtimeService);
  readonly items = signal<InboxItem[]>([]);
  readonly formatWhen = formatWhen;
  readonly slaLabel = slaLabel;

  constructor() {
    effect(() => {
      this.realtime.inboxTick();
      this.reload();
    });
  }

  ngOnInit(): void {
    this.reload();
  }

  reload(): void {
    this.api.inbox().subscribe((items) => this.items.set(items));
  }
}
