# FlowForge — Workflow Automation and Approval Management System

FlowForge is an enterprise-style ASP.NET Core MVC web application (.NET 9 LTS, EF Core 9, SQL Server, ASP.NET Core Identity, SignalR, Serilog) that automates business requests, sequential approval processes, task assignments, real-time notifications, audit history, and reporting for IT, HR, Finance, and Administration departments.

## Highlights
- Authentication + role-based authorization (Administrator, Employee, Manager, IT Staff)
- Versioned workflow templates and step-based workflow builder (Approval / Task / Completion)
- Request submission with human-readable numbers (`REQ-YYYY-000001`), secure attachments, progress tracking, revision flow
- Sequential workflow engine with transactional state machine, concurrency protection, duplicate-approval prevention
- Automatic task creation for IT Staff and workflow advancement on task completion
- Real-time notifications via SignalR (bell, unread badge, dropdown, history, mark as read)
- Immutable audit logs + per-request workflow history (UTC stored, displayed in configured time zone)
- Administrator reporting module with CSV export and filters
- xUnit automated tests for the workflow engine and concurrency / invalid state transitions
- Responsive Bootstrap 5 UI (Fluent / SaaS-inspired palette `#2563EB / #0F172A / #F8FAFC`)

## Solution Structure
- `WorkflowAutomationSystem` — ASP.NET Core MVC web application
- `WorkflowAutomationSystem.Tests` — xUnit test project

See `ARCHITECTURE.md` for module diagrams and design decisions, and `DEPLOYMENT.md` for step-by-step setup, migrations, and production notes.

## Quick Start (Development)
1. Open `WorkflowAutomationSystem.sln` in Visual Studio 2022 (17.8+), or use the .NET CLI.
2. Ensure your SQL Server connection string in `WorkflowAutomationSystem/appsettings.Development.json` points to your instance.
3. In Package Manager Console (inside the `WorkflowAutomationSystem` project folder):
   - `dotnet restore`
   - `dotnet build`
   - `dotnet test ..\WorkflowAutomationSystem.Tests\WorkflowAutomationSystem.Tests.csproj`
   - `dotnet run`
4. On first run, `DbInitializer` applies migrations, seeds roles, departments, and development test accounts.

## Development Test Accounts (DEV ONLY)
| Role | Email | Password |
|---|---|---|
| Administrator | admin@flowforge.local | Admin@12345 |
| Manager | manager@flowforge.local | Manager@12345 |
| Employee | employee@flowforge.local | Employee@12345 |
| IT Staff | itstaff@flowforge.local | ITStaff@12345 |

> Public registration always assigns only the `Employee` role. Privileged roles are assigned by an Administrator on the Users screen.

## License
Portfolio project — use and modify freely.