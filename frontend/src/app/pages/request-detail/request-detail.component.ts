import { Component, OnDestroy, OnInit, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { formatMoney, formatWhen, slaLabel } from '../../core/format';
import { RequestDetail, RequestStage } from '../../core/models';
import { RealtimeService } from '../../core/realtime.service';

@Component({
  selector: 'app-request-detail',
  imports: [FormsModule, RouterLink],
  templateUrl: './request-detail.component.html',
  styleUrl: './request-detail.component.scss'
})
export class RequestDetailComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly realtime = inject(RealtimeService);

  readonly request = signal<RequestDetail | null>(null);
  readonly rationale = signal('');
  readonly error = signal('');
  readonly busy = signal(false);
  readonly formatWhen = formatWhen;
  readonly formatMoney = formatMoney;
  readonly slaLabel = slaLabel;
  private requestId = '';

  constructor() {
    effect(() => {
      const update = this.realtime.lastRequest();
      if (update && update.id === this.requestId) {
        this.request.set(update);
      }
    });
  }

  ngOnInit(): void {
    this.requestId = this.route.snapshot.paramMap.get('id') ?? '';
    this.reload();
    void this.realtime.joinRequest(this.requestId);
  }

  ngOnDestroy(): void {
    void this.realtime.leaveRequest(this.requestId);
  }

  currentStage(): RequestStage | undefined {
    return this.request()?.stages.find((stage) => stage.status === 'Active' || stage.status === 'Escalated');
  }

  canDecide(): boolean {
    const item = this.request();
    const userId = this.auth.user()?.id;
    return !!item?.canActOnCurrentStage && !!userId && item.requesterId !== userId;
  }

  reload(): void {
    this.api.request(this.requestId).subscribe({
      next: (request) => this.request.set(request),
      error: () => this.error.set('Unable to load this request.')
    });
  }

  submitDraft(): void {
    this.api.submitRequest(this.requestId).subscribe((request) => this.request.set(request));
  }

  resubmit(): void {
    this.api.resubmitRequest(this.requestId).subscribe((request) => this.request.set(request));
  }

  cancel(): void {
    this.api.cancelRequest(this.requestId).subscribe((request) => this.request.set(request));
  }

  decide(kind: 'approve' | 'changes' | 'reject'): void {
    const request = this.request();
    const stage = this.currentStage();
    if (!request || !stage || !this.canDecide()) {
      return;
    }
    if (kind !== 'approve' && !this.rationale().trim()) {
      this.error.set('A rationale is required when rejecting or requesting changes.');
      return;
    }
    this.busy.set(true);
    this.error.set('');
    const call = kind === 'approve'
      ? this.api.approve(request.id, stage.id, stage.concurrencyStamp, this.rationale())
      : kind === 'changes'
        ? this.api.requestChanges(request.id, stage.id, stage.concurrencyStamp, this.rationale())
        : this.api.reject(request.id, stage.id, stage.concurrencyStamp, this.rationale());

    call.subscribe({
      next: (updated) => {
        this.request.set(updated);
        this.rationale.set('');
        this.busy.set(false);
      },
      error: (err) => {
        this.busy.set(false);
        this.error.set(err.status === 409
          ? 'Another approver already acted on this stage. The timeline has been refreshed.'
          : err.status === 403 && err.error?.detail
            ? err.error.detail
            : 'The decision could not be recorded.');
        this.reload();
      }
    });
  }
}
