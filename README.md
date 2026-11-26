# FleetOps – Intelligent Fleet & Delivery Management Platform

**A Full-Stack .NET Project | DEPI – Full Stack .NET Web Developer**

FleetOps is a proposed web-based fleet and delivery management platform designed to help organizations manage vehicles, drivers, deliveries, maintenance activities, fuel expenses, and operational performance through a centralized system.

The project aims to simplify fleet operations, improve delivery coordination, and support better vehicle allocation decisions through a transparent, rule-based recommendation engine.

> **Project Status:** Early Development — Initial frontend work has been completed, and the database design (ERD) is being finalized. Backend implementation and system integration are the next major development activities.

---

## Table of Contents

- [Project Overview](#project-overview)
- [Problem Statement](#problem-statement)
- [Project Objectives](#project-objectives)
- [Planned Features](#planned-features)
- [Target Users](#target-users)
- [Technology Stack](#technology-stack)
- [Vehicle Recommendation System](#vehicle-recommendation-system)
- [Project Scope](#project-scope)
- [Project Timeline](#project-timeline)
- [Repository Structure](#repository-structure)
- [Development Workflow](#development-workflow)
- [Team](#team)
- [Project Documentation](#project-documentation)
- [Key Performance Indicators (KPIs)](#key-performance-indicators-kpis)
- [Quality, Security & Testing](#quality-security--testing)
- [Delivery Tracking & Assignment Rules](#delivery-tracking--assignment-rules)
- [Expense Data & Calculated Totals](#expense-data--calculated-totals)
- [Notifications: Persistent Records vs. Interface Messages](#notifications-persistent-records-vs-interface-messages)
- [Future Improvements](#future-improvements)

---

## Project Overview

FleetOps aims to provide a centralized platform for managing fleet operations and delivery workflows. It will allow authorized users to maintain operational records, coordinate deliveries, monitor vehicle availability, track maintenance activities and individual operating-expense transactions, and review fleet performance through dashboards and reports. Aggregate values such as total expenses per vehicle or monthly fuel costs will be calculated from the underlying records rather than stored as duplicated values.

A key component of the platform will be an intelligent decision-support feature that evaluates vehicle eligibility and ranks suitable vehicles for a delivery based on operational constraints and configurable criteria.

The project is being developed as part of the **DEPI Full Stack .NET Web Developer program**.

## Problem Statement

Managing fleet operations involves coordinating vehicles, drivers, deliveries, maintenance schedules, and operating expenses. When this information is maintained using disconnected tools or manual processes, organizations may face difficulties tracking delivery progress, identifying available vehicles, monitoring operational costs, and making consistent allocation decisions.

FleetOps aims to address these challenges by bringing essential fleet management activities into one system and providing data-driven insights to support operational decisions.

## Project Objectives

- Centralize vehicle, driver, delivery, maintenance, and fuel-expense management.
- Simplify delivery creation, resource assignment, and status tracking.
- Recommend suitable vehicles based on delivery requirements and operational constraints.
- Provide dashboards and KPIs for monitoring fleet utilization, delivery performance, and operating costs.
- Support secure, role-based access to system functionality.
- Improve visibility into vehicle availability and maintenance-related downtime.
- Build a maintainable and testable web application using modern .NET technologies.

## Planned Features

The following features are planned for the initial version of FleetOps.

### 1. Authentication & Authorization

- User authentication and secure access.
- Role-based permissions for different user types.
- Access control for administrative and operational functions.

### 2. Vehicle Management

- Create, view, update, and manage vehicle records.
- Track vehicle capacity and availability.
- Monitor maintenance status and assignment eligibility.

### 3. Driver Management

- Maintain driver profiles and relevant information.
- Track driver availability.
- Support driver assignment to deliveries.

### 4. Delivery Management

- Create and manage delivery records.
- Capture delivery requirements and scheduling information.
- Assign eligible vehicles and available drivers.
- Validate that vehicles and drivers are not already assigned to overlapping deliveries.
- Track delivery progress through defined statuses and driver-submitted updates. The initial version does not provide continuous GPS tracking.

### 5. Intelligent Vehicle Recommendations

- Filter out vehicles that do not satisfy mandatory requirements.
- Rank eligible vehicles using configurable criteria.
- Explain the main factors behind each recommendation.
- Allow authorized users to review and confirm assignments.

### 6. Maintenance Management

- Record maintenance activities and service history.
- Identify vehicles that are unavailable due to maintenance.
- Support maintenance-related fleet availability monitoring.

### 7. Fuel & Expense Tracking

- Store individual expense transactions associated with a vehicle, such as fuel purchases and other approved operating costs.
- Record relevant transaction details, including the expense type, amount, date, associated vehicle, and an optional description.
- For fuel transactions, include fuel quantity and price per liter if the team needs fuel-consumption analysis.
- Calculate total, monthly, and category-based expenses from the stored transactions using database queries or application logic.
- Avoid storing calculated totals as ordinary Vehicle attributes, since those values can become outdated when transactions are added, edited, or deleted.
- Provide cost-related indicators based on the available records.

An Expense record represents an actual transaction. A vehicle's total expenses are derived by aggregating its related Expense records; the total is not stored as a separate transaction or duplicated Vehicle attribute.

### 8. Dashboard & Analytics

- Display key fleet and delivery performance indicators.
- Monitor delivery completion and timeliness.
- Review vehicle utilization, fuel costs, and maintenance downtime where sufficient data is available.

### 9. In-App Notifications & Website Feedback

- Display temporary success, error, and validation messages directly in the website interface. These messages do not require database records.
- If the requirements include persistent user notifications, store notification records associated with the intended user. Examples include delivery assignments and important delivery-status changes.
- If persistent notifications are implemented, allow users to view their notification history and distinguish read from unread notifications.
- Use SignalR where appropriate to push new persistent notifications to connected users in real time.

A Notification entity is only required for notifications that must be saved and retrieved later. Temporary interface messages, such as "Vehicle added successfully," remain UI feedback and do not need a Notification record. The team should confirm whether persistent notification history is part of the initial release.

*These features describe the planned scope and may be refined during requirements analysis.*

## Target Users

| Role | Responsibilities |
|---|---|
| Administrator | Manage users, roles, permissions, and system-level settings. |
| Fleet Manager | Monitor vehicles, maintenance, expenses, and fleet performance. |
| Dispatcher | Create deliveries, review recommendations, assign resources, and monitor progress. |
| Driver | View assigned deliveries and submit permitted delivery status updates. |

## Technology Stack

The following technologies are planned for the project. Their exact responsibilities depend on the final application architecture and will be confirmed during system analysis and design.

| Technology | Planned Purpose |
|---|---|
| C# | Application and business logic |
| ASP.NET Core | Backend development |
| ASP.NET Core MVC | Serving the web application's pages and views |
| ASP.NET Core Web API | Providing HTTP endpoints for frontend operations and integrations, where needed |
| Entity Framework Core | Accessing and managing database records through C# objects and queries |
| SQL Server | Relational database management |
| ASP.NET Core Identity | Authentication and identity management |
| JavaScript | Client-side interactions |
| SignalR | Pushing real-time updates to connected users when the feature requires it |
| Microsoft Azure | Potential hosting and cloud deployment |
| Git & GitHub | Version control and team collaboration |

## Vehicle Recommendation System

FleetOps is planned to include a transparent, rule-based recommendation engine to assist dispatchers in selecting suitable vehicles for deliveries.

The proposed workflow is:

1. **Collect requirements:** Identify the delivery's required capacity, destination or estimated distance, scheduled time window, and any other mandatory constraints.
2. **Apply eligibility checks:** Exclude vehicles that are unavailable, under maintenance, below the required capacity, or already assigned to another delivery during an overlapping time window.
3. **Evaluate eligible vehicles:** Compare the remaining vehicles using agreed ranking criteria, such as estimated fuel cost, distance, and vehicle utilization. The team must define which criteria will be used and their relative weights.
4. **Rank recommendations:** Present eligible vehicles in ranked order and explain the main factors behind each recommendation. If criteria use different units or scales, normalize their values before combining them into a score.
5. **Confirm the assignment:** Allow an authorized dispatcher to review and confirm the selected vehicle and driver. The system must validate availability again at confirmation time to prevent conflicting assignments.

Driver assignment is also subject to eligibility checks: the driver must be available and must not already be assigned to another delivery during an overlapping time window.

The initial implementation is intended to use explainable rules rather than a trained machine-learning model. Mandatory eligibility checks determine which vehicles can be considered; ranking criteria then order only the eligible vehicles. The team must define the scoring formula and criteria weights before implementation. Recommendations support human decision-making and do not guarantee a globally optimal vehicle.

**Example:** If a delivery requires a vehicle with a capacity of 1,000 kg, a vehicle rated for only 500 kg must be excluded, even if it has the lowest estimated fuel cost. Mandatory eligibility constraints take priority over scoring.

## Project Scope

### In Scope — Initial Version

- User authentication and role-based authorization.
- Vehicle and driver management.
- Delivery creation, assignment, and status-based tracking without continuous GPS tracking.
- Validation of vehicle and driver availability, including prevention of overlapping assignments.
- Maintenance record management.
- Individual fuel and operating-expense transaction records, with totals calculated from those records.
- Rule-based vehicle recommendations.
- Operational dashboards and KPIs.
- In-app feedback messages and, if persistent notification history is included in the final requirements, user-specific notifications with real-time delivery.
- Database design and integration.
- Testing, technical documentation, and deployment preparation.

### Out of Scope — Initial Version

- Native Android and iOS applications.
- Advanced route optimization using live traffic data.
- Direct integration with physical GPS tracking devices.
- Fully autonomous dispatching.
- Production-grade machine learning requiring extensive historical data.
- Third-party fuel payment, ERP, or logistics platform integrations unless approved.

These boundaries may be revised if project requirements change and the team approves the additional work.

## Project Timeline

The project follows the target dates specified in the DEPI project schedule. These are target dates, not confirmation that each milestone was completed. The team should update actual completion status separately, especially for milestones whose target dates have already passed.

| Phase | Target Deadline |
|---|---|
| Project Planning & Management | 16 October 2026 |
| Literature Review | 16 October 2026 |
| Requirements Gathering | 16 October 2026 |
| System Analysis & Design | 6 November 2026 |
| Implementation | 30 November 2026 |
| Testing, Reports & Final Presentation | 4 December 2026 |

The project phases may overlap. Dates and internal milestones will be reviewed with the team and supervisor as needed.

### Key Milestones

| Milestone | Target Date | Actual Status |
|---|---|---|
| Planning and requirements baseline | 16 October 2026 |
| System design approved | 6 November 2026 | 
| Core application integrated | 16 November 2026 | 
| Core workflows completed | 24 November 2026 | 
| Feature freeze and testing | 27 November 2026 | 
| Implementation package completed | 30 November 2026 |
| Final presentation and documentation | 10 December 2026 | Pending |


## Repository Structure

The repository is expected to evolve as development progresses. The following structure is a proposed starting point:

```text
FleetOps/
├── docs/
│   ├── 01-Project-Planning/
│   ├── 02-Literature-Review/
│   ├── 03-Requirements/
│   ├── 04-System-Analysis-Design/
│   └── 05-Testing-and-Reports/
├── src/
│   ├── FleetOps.Web/
│   ├── FleetOps.Services/
│   └── FleetOps.Data/
├── tests/
│   └── FleetOps.Tests/
└── README.md
