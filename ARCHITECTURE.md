# FlowForge Architecture

## Layered MVC Architecture
- **Presentation** — Controllers -> ViewModels -> Razor Views -> `wwwroot` (Bootstrap 5, Chart.js, jQuery, Bootstrap Icons), SignalR Hub.
- **Application / Service layer** — `WorkflowEngineService`, `RequestService`, `TaskService`, `ApprovalService`, `NotificationService`, `AuditService`, `ReportService`, `WorkflowTemplateService`, `WorkflowStepService`, `UserService`, `DepartmentService`, `DashboardService`, `FileStorageService`, `CurrentUserService`.
- **Data Access** — `ApplicationDbContext` with Fluent API configurations, EF Core migrations, one justified repository (`WorkflowTemplateRepository` for versioned template queries).
- **Infrastructure** — Identity, Serilog, SignalR, BackgroundServices (`OverdueRequestWorker`), `TimeZoneHelper`, `SecurityHeadersMiddleware`, `ICurrentUserService`, `IEmailSender` (dev stub).

## Workflow State Machine
- **Request statuses**: `Draft`, `PendingApproval`, `ReturnedForRevision`, `InProgress`, `Completed`, `Rejected`, `Cancelled`, `Overdue`
- **Step instance statuses**: `Pending`, `Approved`, `Rejected`, `Returned`, `Completed`, `Skipped`, `Cancelled`
- **Task statuses**: `Pending`, `InProgress`, `Completed`, `Cancelled`

Transitions:
- Submit -> `PendingApproval`, first step instance created, approver resolved (user or role, preferring same department).
- Approve -> step `Approved`; if next step exists -> new step instance; if next step is `Task` -> `WorkflowTask` created and request `InProgress`; if next step is `Completion` or no next step -> request `Completed`.
- Reject -> step `Rejected`, remaining pending steps `Cancelled`, request `Rejected`.
- Return for revision -> step `Returned`, request `ReturnedForRevision`; requester resubmits -> step back to `Pending`, request `PendingApproval`.
- Task complete -> task `Completed`, step `Completed`, workflow advances.
- Cancel -> pending steps/tasks `Cancelled`, request `Cancelled`.
- Background `OverdueRequestWorker` marks past-due active requests `Overdue` and notifies.

## Concurrency & Data Integrity
- `WorkflowEngineService.ProcessApprovalAsync` runs inside an EF Core serializable transaction with re-read of request + step instance inside the transaction.
- Guards: current step must match `CurrentStepInstanceId`; step status must be `Pending`; acting user must be the assigned approver, role holder (when no user assigned), or Administrator; required comment enforced.
- `RowVersion` concurrency tokens on `WorkflowRequest`, `WorkflowStepInstance`, `WorkflowTask`.
- Unique indexes: `WorkflowRequests.RequestNumber`, `Departments.Name`, `WorkflowTemplateVersions (WorkflowTemplateId, VersionNumber)`, `WorkflowStepDefinitions (WorkflowTemplateVersionId, Order)`.
- `REQ-YYYY-000001` numbers generated under a serializable transaction to prevent duplicates.

## Versioning of Workflow Templates
- Every template has versions (`WorkflowTemplateVersion`); the current version is marked `IsCurrent`.
- Requests pin `WorkflowTemplateVersionId`, so editing a template creates a new version and never mutates active requests.
- Once a version has any pinned request, step structure cannot be modified — the user must create a new version from the Step Builder.

## Security
- Identity password rules, lockout (5 failures / 15 min), account activation flag `IsActive`.
- Role + policy authorization server-side on every controller/action; resource-level checks in services (only owner, assigned approver, assigned task user, or Administrator can access).
- Anti-forgery on all POST forms; ViewModels only on forms (no entity overposting).
- Secure attachments: whitelist extensions, 10 MB limit, magic-byte checks, GUID server filenames, storage in `App_Data/Uploads` outside `wwwroot`, authorized download endpoint with path-traversal guard.
- UTC timestamps in SQL Server; configured local timezone via `TimeZoneHelper`.
- Security headers middleware (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, `Content-Security-Policy`), HTTPS redirect, HSTS in non-development.
