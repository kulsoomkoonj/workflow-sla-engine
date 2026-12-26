import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  AuditEvent,
  CreateRequestPayload,
  DashboardMetrics,
  InboxItem,
  PagedResult,
  RequestDetail,
  RequestListItem,
  RequestStatus,
  Template,
  UpsertTemplate
} from './models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  dashboard() {
    return this.http.get<DashboardMetrics>('/api/dashboard/metrics');
  }

  templates(includeInactive = false) {
    return this.http.get<Template[]>('/api/templates', {
      params: new HttpParams().set('includeInactive', includeInactive)
    });
  }

  template(id: string) {
    return this.http.get<Template>(`/api/templates/${id}`);
  }

  createTemplate(payload: UpsertTemplate) {
    return this.http.post<Template>('/api/templates', payload);
  }

  updateTemplate(id: string, payload: UpsertTemplate) {
    return this.http.put<Template>(`/api/templates/${id}`, payload);
  }

  deactivateTemplate(id: string) {
    return this.http.delete<void>(`/api/templates/${id}`);
  }

  requests(status?: RequestStatus | '', search?: string, page = 1, pageSize = 20) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (status) {
      params = params.set('status', status);
    }
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<PagedResult<RequestListItem>>('/api/requests', { params });
  }

  request(id: string) {
    return this.http.get<RequestDetail>(`/api/requests/${id}`);
  }

  createRequest(payload: CreateRequestPayload) {
    return this.http.post<RequestDetail>('/api/requests', payload);
  }

  submitRequest(id: string) {
    return this.http.post<RequestDetail>(`/api/requests/${id}/submit`, {});
  }

  resubmitRequest(id: string) {
    return this.http.post<RequestDetail>(`/api/requests/${id}/resubmit`, {});
  }

  cancelRequest(id: string) {
    return this.http.post<RequestDetail>(`/api/requests/${id}/cancel`, {});
  }

  inbox() {
    return this.http.get<InboxItem[]>('/api/requests/inbox');
  }

  approve(requestId: string, stageId: string, concurrencyStamp: string, rationale: string) {
    return this.http.post<RequestDetail>(`/api/requests/${requestId}/stages/${stageId}/approve`, {
      concurrencyStamp,
      rationale
    });
  }

  requestChanges(requestId: string, stageId: string, concurrencyStamp: string, rationale: string) {
    return this.http.post<RequestDetail>(`/api/requests/${requestId}/stages/${stageId}/request-changes`, {
      concurrencyStamp,
      rationale
    });
  }

  reject(requestId: string, stageId: string, concurrencyStamp: string, rationale: string) {
    return this.http.post<RequestDetail>(`/api/requests/${requestId}/stages/${stageId}/reject`, {
      concurrencyStamp,
      rationale
    });
  }

  audit(search?: string, page = 1, pageSize = 25) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<PagedResult<AuditEvent>>('/api/audit', { params });
  }
}
