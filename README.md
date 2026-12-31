# workflow-sla-engine

[![CI](https://github.com/kulsoomkoonj/workflow-sla-engine/actions/workflows/ci.yml/badge.svg)](https://github.com/kulsoomkoonj/workflow-sla-engine/actions/workflows/ci.yml)
![License: MIT](https://img.shields.io/badge/License-MIT-1F2937?style=flat-square)

Multi-stage approval and SLA workflow engine for internal engineering, finance, and operations requests. Admins define reusable templates, requesters submit structured work, approvers act from a role-scoped inbox, and a background monitor escalates stages that approach or breach their SLA clocks.

This repository is a private portfolio showcase for **Kulsoom Koonj**. It is intentionally separate from the Python/OpenCV `document-quality-gate` project and is meant to demonstrate production-style **C# / .NET** and **Angular / TypeScript** engineering.

## Architecture

```mermaid
flowchart LR
  subgraph Client
    NG["Angular 19 SPA<br/>Signals, guards, interceptors"]
  end

  subgraph API["ASP.NET Core API"]
    REST["REST controllers<br/>JWT + policy RBAC"]
    HUB["SignalR hub<br/>/hubs/workflows"]
    WORKER["BackgroundService<br/>SLA monitor"]
  end

  subgraph Data
    EF["EF Core"]
    PG[("PostgreSQL 16")]
  end

  NG -->|"HTTPS /api + JWT"| REST
  NG -->|"WebSockets"| HUB
  REST --> EF
  WORKER --> EF
  WORKER -->|"SLA alerts"| HUB
  REST -->|"request transitions"| HUB
  EF --> PG
```

**Angular 19 + SignalR → ASP.NET Core API & BackgroundService → EF Core + PostgreSQL**

### Backend (`backend/`)

Clean layered solution on .NET 9:

| Layer | Responsibility |
| --- | --- |
| `WorkflowSlaEngine.Domain` | Entities, enums, stage transition rules |
| `WorkflowSlaEngine.Application` | Use cases, validation, SLA calculation |
| `WorkflowSlaEngine.Infrastructure` | EF Core, Identity, JWT, seeder, hosted SLA worker |
| `WorkflowSlaEngine.Api` | Controllers, SignalR hub, problem details, Swagger |

### Frontend (`frontend/`)

Angular 19 standalone application with Signals, reactive forms, route guards, HTTP interceptors, and `@microsoft/signalr`.

## What the product does

- Admins maintain workflow templates with ordered stages, required roles, and per-stage SLA hours.
- Requesters create drafts or submit immediately, then follow a live stage timeline.
- Approvers see only stages that match their role. Approve is allowed with optional commentary; reject and request-changes require a rationale.
- Optimistic concurrency stamps prevent two approvers from double-acting on the same stage. The losing request receives HTTP 409.
- `SlaMonitorBackgroundService` scans active stages, emits approaching-SLA warnings, escalates breaches, writes immutable audit events, and broadcasts SignalR alerts.
- The audit log is append-only. EF Core rejects updates or deletes of audit rows.

## Screenshots

| Login | Dashboard |
| --- | --- |
| ![Login](docs/screenshots/login.png) | ![Dashboard](docs/screenshots/dashboard.png) |

| Request timeline | Templates |
| --- | --- |
| ![Request detail timeline](docs/screenshots/request_detail_timeline.png) | ![Workflow templates](docs/screenshots/workflow_templates.png) |

![Audit log](docs/screenshots/audit_log.png)

## Demo accounts

Published demo accounts exist only when demo seeding is enabled. `Seed:DemoData` defaults to `false`. The Development environment enables seeding by default so `dotnet run` still creates these users. Docker Compose sets `Seed__DemoData=true` explicitly. Production never creates these accounts, even if the flag is set, and logs a warning if it is.

| Username | Password | Roles |
| --- | --- | --- |
| `admin` | `Admin123!` | Admin, Approver, Requester |
| `approver` | `Approver123!` | Approver |
| `requester` | `Requester123!` | Requester |

When seeding is enabled, templates include Cloud Infrastructure Budget, Production Access, Vendor Onboarding, and Contract Sign-off. Sample requests include healthy, approaching, breached, approved, rejected, returned, and draft states.

## Run with Docker Compose

```bash
docker compose up --build
```

- App: [http://localhost:8080](http://localhost:8080)
- Swagger: [http://localhost:8080/swagger](http://localhost:8080/swagger)
- Health: [http://localhost:8080/api/health](http://localhost:8080/api/health)

The API applies EF Core migrations on startup and creates Identity roles. Docker Compose runs the API as Development and sets `Seed__DemoData=true`, so the published demo accounts and synthetic sample data are created for local use. PostgreSQL stays on the Compose network and is not published to the host.

## Local development

Requirements: .NET 9 SDK, Node 22, PostgreSQL 16. Copy `.env.example` if you want a local reference for connection strings and JWT settings. Do not commit a real `.env` file.

```bash
# database
createdb workflow_sla   # or use the connection string in appsettings.json

# API (Development enables demo seeding by default)
cd backend
dotnet ef database update --project src/WorkflowSlaEngine.Infrastructure --startup-project src/WorkflowSlaEngine.Api
dotnet run --project src/WorkflowSlaEngine.Api

# UI
cd frontend
npm ci
npm start
```

Angular dev server: [http://localhost:4200](http://localhost:4200). The proxy forwards `/api` and `/hubs` to `http://127.0.0.1:5080`.

## Tests

```bash
# Backend integration + unit tests against PostgreSQL
cd backend
dotnet test

# Frontend unit tests + production build
cd frontend
npx ng test --watch=false --browsers=ChromeHeadless
npx ng build --configuration production
```

Backend tests create isolated databases, apply migrations from empty, and cover authentication, RBAC denials, multi-stage transitions, optimistic concurrency, and SLA escalation idempotency.

## API overview

| Method | Path | Auth |
| --- | --- | --- |
| `POST` | `/api/auth/login` | Anonymous |
| `POST` | `/api/auth/refresh` | Refresh cookie |
| `POST` | `/api/auth/logout` | Bearer |
| `GET` | `/api/auth/me` | Bearer |
| `GET/POST/PUT/DELETE` | `/api/templates` | Bearer; writes Admin |
| `GET/POST` | `/api/requests` | Bearer |
| `GET` | `/api/requests/inbox` | Approver or Admin |
| `POST` | `/api/requests/{id}/stages/{stageId}/approve\|request-changes\|reject` | Approver or Admin |
| `GET` | `/api/dashboard/metrics` | Bearer |
| `GET` | `/api/audit` | Approver or Admin |
| `GET` | `/api/health` | Anonymous |
| Hub | `/hubs/workflows` | JWT (`access_token` query for WebSockets) |

Errors use RFC 7807 problem details. Login and refresh are rate limited.

## Security and concurrency notes

- Passwords are hashed with ASP.NET Core Identity (PBKDF2).
- Access tokens are short-lived JWTs. Refresh tokens are stored hashed, rotated on use, and issued as `HttpOnly` cookies.
- Authorization is policy-based: `AdminOnly`, `ApproverOrAdmin`, `RequesterOrAdmin`, plus stage-level required-role checks.
- Each request stage carries a `ConcurrencyStamp`. Clients must send the stamp they loaded. A stale stamp, or a concurrent EF Core update, returns 409 Conflict.
- Audit events are immutable at the persistence layer.
- CORS is origin-restricted and credentialed for the refresh cookie.
- Demo accounts with published passwords are created only when demo seeding is enabled. The default is off. Development enables seeding unless `Seed:DemoData` is explicitly `false`. Production never seeds demo accounts, even if `Seed:DemoData` is set, and logs a warning in that case.

## Honest limitations

- Demo roles are coarse (`Admin`, `Approver`, `Requester`). A production deployment would add department-scoped approver groups and delegation.
- SLA hours are wall-clock hours, not business calendars or holiday schedules.
- File attachments, email/SMS notification, and multi-tenant isolation are out of scope.
- The SLA monitor is a single-process poller. Horizontal scale would need a lease or `FOR UPDATE SKIP LOCKED` claim.
- Refresh cookies are `Secure` only on HTTPS. Local HTTP demo traffic uses `SameSite=Lax` without `Secure`.
- Seed data and signing keys are for local demonstration only. Do not enable demo seeding on a shared or internet-facing deployment. Production refuses to create the published demo accounts.

## AI-Assisted Development Disclosure

This project was designed and implemented with AI assistance (Cursor / Grok) under the direction of Kulsoom Koonj. Architecture choices, domain rules, security controls, tests, and documentation were reviewed against the running application. No confidential employer data, paid APIs, or mocked persistence layers are used. Synthetic seed data is clearly fictional.

## License

MIT © 2026 Kulsoom Koonj. See [LICENSE](LICENSE).
