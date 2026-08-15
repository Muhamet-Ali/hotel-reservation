# Aurelia Hotel Reservation System

A modern hotel reservation platform built with ASP.NET Core MVC, Clean Architecture, EF Core and SQL Server.

## Features

* User registration and login with ASP.NET Core Identity
* Role-based authorization: User, Admin and SuperAdmin
* Room types, rooms and room image management
* Room search and availability filtering by date range
* Reservation creation and user reservation history
* English and Turkish localization
* Dynamic content translation infrastructure with DeepL
* Secure reservation flow with server-side availability validation
* Concurrency protection for simultaneous booking attempts
* SQL Server locking with `Serializable Transaction`, `UPDLOCK` and `HOLDLOCK`
* Clean, responsive luxury hotel interface

## Architecture

```text
HotelReservation.Domain
├── Entities
├── Enums
└── Constants

HotelReservation.Application
├── DTOs
├── Interfaces
│   ├── Repositories
│   └── Services
└── Common

HotelReservation.Infrastructure
├── Persistence
├── Repositories
├── Services
└── Identity

HotelReservation.Web
├── Areas
├── Controllers
├── Views
├── ViewComponents
├── Localization
├── Resources
└── wwwroot
```

## Request Flow

```text
Controller
→ Service Interface
→ Service
→ Repository Interface
→ Repository
→ AppDbContext
→ SQL Server
```

## Reservation Concurrency Protection

A simple availability check is not enough when two users try to reserve the same room at the same time.

This project protects reservation creation with:

```text
Serializable Transaction
→ Room-level SQL lock with UPDLOCK + HOLDLOCK
→ Availability check inside the transaction
→ Reservation save
→ Commit
```

This prevents overlapping reservations for the same room and date range.

## Technologies

* .NET 8
* ASP.NET Core MVC
* C#
* Entity Framework Core
* SQL Server
* ASP.NET Core Identity
* Clean Architecture
* Repository and Service Pattern
* LINQ
* Tailwind CSS
* xUnit
* Git and GitHub

## Localization

Supported languages:

```text
English (en-US)
Turkish (tr-TR)
```

Static interface texts are managed with `.resx` resource files. Dynamic room and room type content is designed to support translation through DeepL.

## Planned DevOps Roadmap

```text
GitHub Actions CI
→ Docker
→ Docker Image Registry
→ Azure Deployment
→ Continuous Deployment
```

## Getting Started

```bash
git clone https://github.com/Muhamet-Ali/hotel-reservation.git
cd hotel-reservation
dotnet restore
dotnet build
```

Configure your local SQL Server connection and required secrets before running the application.

```bash
dotnet run --project HotelReservation.Web
```

## Security Notes

* API keys, connection strings and passwords are not committed to GitHub.
* `secrets.json` and development configuration files are excluded with `.gitignore`.
* User authorization is enforced on the server side.
* Reservation ownership is checked before users can access their own reservation data.

## Author

Muhammet Ali
Computer Engineer | .NET Developer
