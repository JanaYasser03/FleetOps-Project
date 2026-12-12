# FleetOps – Intelligent Fleet & Delivery Management Platform

**A Full-Stack .NET 10 Project | DEPI – Full Stack .NET Web Developer**

FleetOps is a web-based fleet and delivery management platform designed to help organizations manage vehicles, drivers, customers, deliveries, payments, maintenance activities, fuel records, operating expenses, and operational performance through a centralized ASP.NET Core Web API backend.

> **Project Status:** Implemented & Refactored — Full backend REST API, EF Core SQL Server database with migrations and seeders, 3-layer architecture (`FleetOps`, `FleetOps.Business`, `FleetOps.Data`), Swagger/OpenAPI documentation, and xUnit unit tests (`FleetOps.Tests`) are in place.

---

## Table of Contents

- [Project Overview](#project-overview)
- [Architecture](#architecture)
- [Implemented Features](#implemented-features)
- [Target Users & Roles](#target-users--roles)
- [Technology Stack](#technology-stack)
- [Vehicle Recommendation System](#vehicle-recommendation-system)
- [Repository Structure](#repository-structure)
- [Project Documentation](#project-documentation)
- [Running & Testing](#running--testing)
- [Configuration](#configuration)
- [Project Scope](#project-scope)

---

## Project Overview

FleetOps provides a centralized platform for managing fleet operations and delivery workflows. Authorized users can maintain vehicle and driver records, coordinate deliveries and assignments, manage customer requests and payments, track vehicle documents and maintenance activities, record fuel purchases and operating expenses, and review fleet performance through dashboard summaries and utilization/cost reports.

Aggregate values such as fuel summaries, fleet utilization, and total costs are calculated dynamically from the underlying transaction records rather than stored as duplicated attributes.

---

## Architecture

FleetOps follows a **3-Layer Architecture** with strict project dependency boundaries:

```
FleetOps (Presentation / Web API)
   └──▶ FleetOps.Business (Business Logic, Services, Seeding)
           └──▶ FleetOps.Data (Data Access, EF Core DbContext, Entities, Migrations)

FleetOps.Tests (xUnit Unit Tests)
   └──▶ FleetOps.Business
```

- **`FleetOps` (Presentation Layer):** ASP.NET Core Web API controllers (`Controllers/` & `Controllers/Api/`), request/response DTOs (`Dtos/`), UI helpers (`Helpers/`), and DI composition root (`Program.cs`). Controllers communicate exclusively through `FleetOps.Business` service interfaces and never inject `ApplicationDbContext`.
- **`FleetOps.Business` (Business Logic Layer):** Service interfaces and implementations (`Services/`), domain view models (`ViewModels/`), role constants (`Security/FleetRoles.cs`), and development/identity seeders (`Seeders/`).
- **`FleetOps.Data` (Data Access Layer):** `ApplicationDbContext`, domain entities (`Entities/`), EF Core entity configurations (`Data/Configurations/`), and database migrations (`Migrations/`).
- **`FleetOps.Tests` (Test Layer):** xUnit unit tests using `Microsoft.EntityFrameworkCore.InMemory` to verify business services.

---

## Implemented Features

### 1. Authentication, Profiles & User Administration
- Cookie-based authentication with ASP.NET Core Identity (`/api/account`: login, logout, current user status, customer registration, change password, forgot/reset password).
- User profile management (`/api/profile`) with automatic sync to linked driver contact details.
- Admin employee & account management (`/api/admin/employees`) with temporary password generation and account activation/deactivation.

### 2. Vehicle, Document & Maintenance Management
- Full CRUD and status tracking for vehicles (`/api/vehicles`).
- Vehicle document management and expiry tracking (`/api/vehicle-documents`).
- Maintenance provider management (`/api/maintenance-providers`) and scheduled/in-progress maintenance records (`/api/maintenance`).

### 3. Driver, Shift & Complaint Management
- Driver management (`/api/drivers`) with license expiry validation and unlinked user account lookup.
- Driver shift scheduling (`/api/shifts`).
- Vehicle issue / complaint tracking (`/api/complaints`) for staff review and resolution.

### 4. Delivery, Assignment & Pricing Management
- Delivery lifecycle management (`/api/deliveries`): creation, status transitions, cancellation, and timeline history.
- Assignment management (`/api/assignments`): assigning and reassigning eligible vehicles and drivers with overlap/availability validation.
- Governorate-based delivery pricing (`/api/pricing`).

### 5. Intelligent Vehicle Recommendations
- Rule-based vehicle recommendation engine (`IRecommendationService` / `VehicleScorer`) that filters out unavailable, under-capacity, or overlapping vehicles and ranks eligible vehicles using configurable criteria.

### 6. Customer & Driver Portals
- **Customer Portal (`/api/customer`):** Dashboard summary, delivery requests with governorate pricing, editing/deleting pending unpaid deliveries, and payment submission.
- **Driver Portal (`/api/driver`):** Driver dashboard, assigned deliveries, status updates, and submitting vehicle issue reports.

### 7. Customers, Payments, Fuel & Expenses
- Customer management (`/api/customers`) with phone uniqueness checks and delivery history.
- Payment recording and management (`/api/payments`) restricted to Admin for mutations, preventing deletion on non-pending deliveries.
- Fuel record tracking and per-vehicle fuel summaries (`/api/fuel-records`).
- Operating expense tracking (`/api/expenses`) restricted to `Admin` and `FleetManager` roles.

### 8. Dashboard & Fleet Reports
- Operational dashboard summary, 7-day delivery activity, and recent deliveries (`/api/dashboard`).
- Comprehensive fleet utilization, driver performance, fuel, maintenance, and cost report (`/api/reports/fleet`).

---

## Target Users & Roles

| Role | Responsibilities |
|---|---|
| `Admin` | Full system access: manage employees/accounts, payments, vehicles, drivers, deliveries, expenses, fuel, maintenance, and reports. |
| `FleetManager` | Manage vehicles, documents, drivers, shifts, maintenance, fuel, expenses, deliveries, assignments, complaints, and reports. |
| `Dispatcher` | Manage deliveries, assignments, customers, and review/update vehicle complaints. |
| `Driver` | Access the Driver Portal to view assigned deliveries, update delivery statuses, and report vehicle issues. |
| `Customer` | Register and access the Customer Portal to request deliveries, manage pending orders, and view/submit payments. |

---

## Technology Stack

| Technology | Purpose |
|---|---|
| C# / .NET 10 | Application logic and backend REST API |
| ASP.NET Core Web API | Controllers, routing, authorization, and `ProblemDetails` |
| Entity Framework Core 10 | ORM, LINQ queries, fluent configurations, and migrations |
| SQL Server | Relational database storage |
| ASP.NET Core Identity | User authentication, roles, and password management |
| Swashbuckle (Swagger) | Interactive OpenAPI documentation in Development (`/swagger`) |
| xUnit & EF Core InMemory | Automated unit testing of business services |
| Git & GitHub | Version control and collaboration |

---

## Vehicle Recommendation System

FleetOps includes a transparent, rule-based recommendation engine (`FleetOps.Business/Services/Recommendation/`) to assist dispatchers in selecting suitable vehicles for deliveries:

1. **Collect requirements:** Delivery capacity, scheduled time window, and operational constraints.
2. **Apply eligibility checks:** Exclude vehicles that are unavailable, under maintenance, below required capacity, or already assigned during an overlapping time window.
3. **Evaluate & rank:** Score eligible vehicles using configurable weights (`RecommendationSettings` and `VehicleScorer`) and explain the ranking factors.
4. **Confirm assignment:** Re-validate vehicle and driver availability at assignment time to prevent conflicting bookings.

---

## Repository Structure

```text
FleetOps-Project/
├── Docs/
│   └── Business Plans/          # ERD, mapping schema, roadmap, business rules & documentation PDFs
├── FleetOps/                    # Presentation layer (ASP.NET Core Web API)
│   ├── Controllers/             # API controllers (no direct DbContext access)
│   ├── Dtos/                    # Request & response DTOs
│   ├── Helpers/                 # UI status styling helpers
│   ├── Models/                  # Presentation models (e.g., ErrorViewModel)
│   └── Program.cs               # Composition root & DI registrations
├── FleetOps.Business/           # Business Logic layer
│   ├── Helpers/                 # Domain display & enum helpers
│   ├── Security/                # Role constants (FleetRoles)
│   ├── Seeders/                 # IdentitySeeder & DemoDataSeeder
│   ├── Services/                # Business service interfaces & implementations
│   └── ViewModels/              # Shared view/service models
├── FleetOps.Data/               # Data Access layer
│   ├── Data/                    # ApplicationDbContext & EF Core configurations
│   ├── Entities/                # Domain entities, enums, and FleetRules
│   └── Migrations/              # EF Core database migrations
├── FleetOps.Tests/              # xUnit unit test project
└── FleetOps.slnx                # Solution file
```

---

## Project Documentation

Design and planning documents are stored in [Docs/Business Plans/](Docs/Business%20Plans/):

- `ERD.jpeg` — Entity Relationship Diagram
- `Mapping Schema.jpeg` — Relational Mapping Schema
- `FleetOps — Project Roadmap.pdf` — Project Roadmap
- `FleetOps_Business_Rules_and_Plan.pdf` — Business Rules and Plan
- `FleetOps_Project_Documentation.pdf` — Full Project Documentation

---

## Running & Testing

```powershell
# Build the solution
dotnet build FleetOps-Project/FleetOps.slnx

# Run unit tests
dotnet test FleetOps-Project/FleetOps.Tests/FleetOps.Tests.csproj

# Run the Web API (Swagger UI available at /swagger in Development)
dotnet run --project FleetOps-Project/FleetOps/FleetOps.csproj
```

---

## Configuration

The admin account password in `FleetOps/appsettings.Development.json` is a local development value only; set the real deployment password with:

```powershell
dotnet user-secrets set "AdminAccount:Password" "<value>" --project FleetOps-Project/FleetOps/FleetOps.csproj
```

Do not commit production secrets or connection strings.

---

## Project Scope

### Out of Scope — Initial Version
- Native Android and iOS applications.
- Advanced route optimization using live traffic data.
- Direct integration with physical GPS tracking devices.
- Fully autonomous dispatching or ML-based prediction models.
- Persistent real-time notification history (SignalR / Notification entity).
- Third-party fuel payment, ERP, or logistics platform integrations.
