# OpsDesk: admin and reporting portal

A back office for a small distribution company: orders, products and stock, users with roles, an audit log, and sales reports that download as Excel, PDF or a ZIP of both.

Built with **ASP.NET Core (.NET 10 LTS)**, **Angular 22**, **SQL Server** (or SQLite for a zero-setup demo), **Entity Framework Core**, **Dapper**, **JWT + ASP.NET Core Identity**, **Tailwind CSS**, **Chart.js**, **ClosedXML**, **PDFsharp** and **xUnit**.

![OpsDesk dashboard](docs/screenshots/02-dashboard.png)

Sample outputs: [Excel report](docs/sample-sales-report.xlsx) and [PDF report](docs/sample-sales-report.pdf).

## Features

- **Dashboard:** revenue, orders, open orders and low-stock KPIs, 12-month revenue chart, orders by status, top products
- **Orders:** server-side paging, search, status and date filters, sortable columns, order detail drawer, status changes
- **Products and stock:** inline editing of price, stock and reorder level, low-stock filter, validation
- **Reports:** sales by category for any date range, as Excel (with totals formulas), PDF (with a chart) or ZIP
- **Security:** JWT bearer auth, ASP.NET Core Identity, three roles (Admin, Manager, Viewer) enforced on the API with policies and in the UI with route guards
- **Audit log:** every login, edit and export is recorded with who, what and when
- **API docs:** Swagger UI at `/swagger`

## Run it locally (2 minutes, no database install)

```bash
cd web && npm ci && npm run build:api && cd ..
cd src/OpsDesk.Api
ASPNETCORE_ENVIRONMENT=Development dotnet run --urls http://localhost:5080
```

On Windows PowerShell use `$env:ASPNETCORE_ENVIRONMENT="Development"; dotnet run --urls http://localhost:5080`.

Open http://localhost:5080 and sign in with one of the demo accounts (password `Demo#2026`):

| Account | Role | Can do |
| --- | --- | --- |
| admin@opsdesk.demo | Admin | Everything, including users and audit log |
| manager@opsdesk.demo | Manager | Edit orders and stock, export reports |
| viewer@opsdesk.demo | Viewer | Read only |

The Development profile uses SQLite and seeds 2,400 orders, 120 products and 80 customers of fake data on first start.

For Angular hot reload, run the API as above and `cd web && npm start`, then open http://localhost:4200 (API calls are proxied).

## Run with SQL Server

`docker compose up --build` starts SQL Server 2022 Developer edition and the app on http://localhost:8080. Starting SQL Server means you accept its EULA, so first create a `.env` file with `ACCEPT_EULA=Y`.

To use your own SQL Server, set `Database:Provider` to `SqlServer` and `ConnectionStrings:SqlServer` in `appsettings.json`.

## Tests

```bash
dotnet test
```

9 integration tests run the real API against a temporary SQLite database: login, 401 for anonymous calls, paging and filters, role checks (viewer can't edit, only admin sees the audit log), validation, and each report format.

## Project layout

```
src/OpsDesk.Domain          Entities and roles
src/OpsDesk.Infrastructure  EF Core DbContext, seeding, Dapper report query, Excel/PDF/ZIP generation
src/OpsDesk.Api             Minimal API endpoints, JWT auth, policies, audit, Swagger; serves the Angular build
web/                        Angular 22 app (standalone components, signals, Tailwind, Chart.js)
tests/OpsDesk.Tests         xUnit integration tests with WebApplicationFactory
tools/screenshots           Playwright script that captures the portfolio screenshots
```

## Screenshots

| | |
| --- | --- |
| ![Orders grid](docs/screenshots/03-orders-grid.png) Orders with server-side paging, filters and sorting | ![Order detail](docs/screenshots/04-order-detail.png) Order detail with status change (audited) |
| ![Low stock](docs/screenshots/05-products-low-stock.png) Products at or below their reorder level | ![Reports](docs/screenshots/06-reports.png) Sales by category, export to Excel, PDF or ZIP |
| ![Users and roles](docs/screenshots/07-users-roles.png) Admin, Manager and Viewer roles | ![Audit log](docs/screenshots/08-audit-log.png) Audit log: who changed what, and when |
| ![PDF report](docs/screenshots/10-pdf-report.png) Generated PDF report | ![Swagger](docs/screenshots/09-swagger.png) Documented REST API (Swagger) |

To capture them again, run the app, then from `tools/screenshots`: `npm i playwright && npx playwright install chromium && node take-screenshots.mjs`. Images land in `docs/screenshots/`.

All data is generated. No real customer data is used.

See also: [SQL Server Tuning Lab](https://github.com/Teeefa7/sql-tuning-lab), five slow queries fixed and measured.
