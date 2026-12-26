export type Role = 'Admin' | 'Approver' | 'Requester';
export type RequestStatus = 'Draft' | 'InProgress' | 'ChangesRequested' | 'Approved' | 'Rejected' | 'Cancelled';
export type StageStatus = 'Pending' | 'Active' | 'Approved' | 'ChangesRequested' | 'Rejected' | 'Escalated' | 'Skipped';
export type StageDecision = 'Approve' | 'RequestChanges' | 'Reject';
export type RequestPriority = 'Low' | 'Normal' | 'High' | 'Critical';
export type SlaState = 'idle' | 'healthy' | 'approaching' | 'breached' | 'completed' | 'completed-late';
export type AuditAction =
  | 'UserLoggedIn' | 'UserLoggedOut' | 'TokenRefreshed'
  | 'TemplateCreated' | 'TemplateUpdated' | 'TemplateDeactivated'
  | 'RequestCreated' | 'RequestSubmitted' | 'RequestResubmitted' | 'RequestCancelled'
  | 'StageApproved' | 'StageChangesRequested' | 'StageRejected'
  | 'SlaApproaching' | 'SlaBreached' | 'StageEscalated';

export interface UserProfile {
  id: string;
  userName: string;
  email: string;
  displayName: string;
  roles: string[];
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: UserProfile;
}

export interface StageDefinition {
  id: string;
  sortOrder: number;
  name: string;
  instructions: string;
  requiredRole: string;
  slaHours: number;
}

export interface Template {
  id: string;
  name: string;
  description: string;
  category: string;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
  stages: StageDefinition[];
}

export interface UpsertStage {
  name: string;
  instructions: string;
  requiredRole: string;
  slaHours: number;
}

export interface UpsertTemplate {
  name: string;
  description: string;
  category: string;
  stages: UpsertStage[];
}

export interface RequestStage {
  id: string;
  sortOrder: number;
  name: string;
  instructions: string;
  requiredRole: string;
  slaHours: number;
  status: StageStatus;
  startedAt: string | null;
  dueAt: string | null;
  completedAt: string | null;
  decisionByDisplayName: string | null;
  decision: StageDecision | null;
  decisionRationale: string | null;
  slaWarningSent: boolean;
  slaBreached: boolean;
  escalatedAt: string | null;
  escalationCount: number;
  concurrencyStamp: string;
  remainingHours: number | null;
  slaState: SlaState;
}

export interface RequestListItem {
  id: string;
  requestNumber: string;
  title: string;
  templateName: string;
  category: string;
  status: RequestStatus;
  priority: RequestPriority;
  requesterDisplayName: string;
  currentStageName: string | null;
  currentStageRole: string | null;
  currentStageDueAt: string | null;
  currentSlaState: SlaState | null;
  createdAt: string;
  updatedAt: string;
}

export interface RequestDetail {
  id: string;
  requestNumber: string;
  templateId: string;
  templateName: string;
  category: string;
  requesterId: string;
  requesterDisplayName: string;
  title: string;
  description: string;
  businessJustification: string;
  priority: RequestPriority;
  amount: number | null;
  costCenter: string | null;
  status: RequestStatus;
  currentStageOrder: number;
  createdAt: string;
  updatedAt: string;
  submittedAt: string | null;
  completedAt: string | null;
  concurrencyStamp: string;
  stages: RequestStage[];
  canActOnCurrentStage: boolean;
  canEdit: boolean;
  canCancel: boolean;
}

export interface InboxItem {
  requestId: string;
  requestNumber: string;
  title: string;
  templateName: string;
  priority: RequestPriority;
  requesterDisplayName: string;
  stageId: string;
  stageName: string;
  requiredRole: string;
  stageStatus: StageStatus;
  dueAt: string | null;
  slaState: SlaState;
  concurrencyStamp: string;
  submittedAt: string;
}

export interface SlaAlert {
  requestId: string;
  requestNumber: string;
  title: string;
  stageId: string;
  stageName: string;
  kind: 'Approaching' | 'Breached' | 'Escalated';
  dueAt: string | null;
  occurredAt: string;
  message: string;
}

export interface DashboardMetrics {
  activeRequests: number;
  pendingApprovals: number;
  overdueEscalations: number;
  approachingSla: number;
  slaComplianceRate: number;
  approvedLast30Days: number;
  rejectedLast30Days: number;
  averageCycleHours: number;
  requestsByStatus: { status: RequestStatus; count: number }[];
  stageThroughput: { stageName: string; completedCount: number; averageHours: number }[];
  attentionQueue: RequestListItem[];
}

export interface AuditEvent {
  id: string;
  occurredAt: string;
  actorUserId: string | null;
  actorDisplayName: string;
  action: AuditAction;
  entityType: string;
  entityId: string | null;
  summary: string;
  detailsJson: string;
}

export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface CreateRequestPayload {
  templateId: string;
  title: string;
  description: string;
  businessJustification: string;
  priority: RequestPriority;
  amount: number | null;
  costCenter: string | null;
  submitImmediately: boolean;
}
