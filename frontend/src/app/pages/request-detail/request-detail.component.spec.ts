import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { convertToParamMap, provideRouter, ActivatedRoute } from '@angular/router';
import { of } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { RequestDetail } from '../../core/models';
import { RealtimeService } from '../../core/realtime.service';
import { RequestDetailComponent } from './request-detail.component';

describe('RequestDetailComponent', () => {
  const currentUserId = 'user-admin';

  function detail(overrides: Partial<RequestDetail> = {}): RequestDetail {
    return {
      id: 'req-1',
      requestNumber: 'REQ-2026-0100',
      templateId: 'tpl-1',
      templateName: 'Production Access',
      category: 'Security',
      requesterId: 'user-requester',
      requesterDisplayName: 'Priya Shah',
      title: 'Temporary prod read',
      description: 'Need read access for incident review.',
      businessJustification: 'INC-9001',
      priority: 'High',
      amount: null,
      costCenter: 'CC-SEC-04',
      status: 'InProgress',
      currentStageOrder: 1,
      createdAt: new Date().toISOString(),
      updatedAt: new Date().toISOString(),
      submittedAt: new Date().toISOString(),
      completedAt: null,
      concurrencyStamp: 'stamp-1',
      canActOnCurrentStage: true,
      canEdit: false,
      canCancel: true,
      stages: [
        {
          id: 'stage-1',
          sortOrder: 1,
          name: 'Security Review',
          instructions: 'Confirm least-privilege scope.',
          requiredRole: 'Approver',
          slaHours: 8,
          status: 'Active',
          startedAt: new Date().toISOString(),
          dueAt: new Date().toISOString(),
          completedAt: null,
          decisionByDisplayName: null,
          decision: null,
          decisionRationale: null,
          slaWarningSent: false,
          slaBreached: false,
          escalatedAt: null,
          escalationCount: 0,
          concurrencyStamp: 'stage-stamp',
          remainingHours: 6,
          slaState: 'healthy'
        }
      ],
      ...overrides
    };
  }

  async function render(request: RequestDetail, userId = currentUserId): Promise<HTMLElement> {
    await TestBed.configureTestingModule({
      imports: [RequestDetailComponent],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: request.id }) } } },
        { provide: ApiService, useValue: { request: () => of(request) } },
        {
          provide: AuthService,
          useValue: {
            user: signal({
              id: userId,
              userName: 'admin',
              email: 'admin@workflow.local',
              displayName: 'Amina Rahman',
              roles: ['Admin', 'Approver', 'Requester']
            })
          }
        },
        {
          provide: RealtimeService,
          useValue: {
            lastRequest: signal<RequestDetail | null>(null),
            joinRequest: async () => undefined,
            leaveRequest: async () => undefined
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(RequestDetailComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function buttonLabels(element: HTMLElement): string[] {
    return Array.from(element.querySelectorAll('button')).map((button) => button.textContent?.trim() ?? '');
  }

  it('hides decision buttons on a request the signed-in user submitted', async () => {
    const element = await render(detail({ requesterId: currentUserId, canActOnCurrentStage: true }));
    expect(buttonLabels(element)).not.toContain('Approve');
    expect(buttonLabels(element)).not.toContain('Request changes');
    expect(buttonLabels(element)).not.toContain('Reject');
    expect(element.querySelector('.decision')).toBeNull();
  });

  it('shows decision buttons when another user submitted the request', async () => {
    const element = await render(detail({ requesterId: 'user-requester', canActOnCurrentStage: true }));
    expect(buttonLabels(element)).toContain('Approve');
    expect(buttonLabels(element)).toContain('Request changes');
    expect(buttonLabels(element)).toContain('Reject');
    expect(element.querySelector('.decision')).not.toBeNull();
  });
});
