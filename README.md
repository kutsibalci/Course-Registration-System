<h1 align="center">Course Registration System</h1>

<p align="center">
  A course registration and management web application built with ASP.NET Core MVC.<br>
  Students browse and apply to courses; administrators manage courses, instructors and applications.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white" />
  <img src="https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4?style=flat-square&logo=dotnet&logoColor=white" />
  <img src="https://img.shields.io/badge/EF_Core-SQLite-003B57?style=flat-square&logo=sqlite&logoColor=white" />
  <img src="https://img.shields.io/badge/C%23-512BD4?style=flat-square&logo=csharp&logoColor=white" />
</p>

---

## Overview

The system separates two roles:

- **Students** register an account, browse the course catalogue, and submit an application to a course.
- **Administrators** sign in to a management area where they can create and edit courses, manage the instructor roster, and review incoming applications.

Data is persisted with **Entity Framework Core** against a **SQLite** database, with schema changes tracked through EF migrations.

## Features

| Area | Capability |
|---|---|
| Accounts | Registration and login (`AccountController`) |
| Catalogue | Browse available courses with details (`KursController`) |
| Applications | Submit an application to a course, with confirmation (`BasvuruController`) |
| Admin — Courses | Create, edit and list courses (`KursEkle`, `KursDuzenle`, `KursYonetimi`) |
| Admin — Instructors | Create, edit and list instructors (`EgitmenEkle`, `EgitmenDuzenle`, `EgitmenYonetimi`) |
| Admin — Applications | Review submitted applications (`BasvuruListesi`) |

## Tech Stack

- **ASP.NET Core MVC** (.NET 10) — controllers, Razor views, view models
- **Entity Framework Core** with **SQLite** — `AppDbContext`, code-first migrations
- **Razor / Bootstrap** — server-rendered views with a shared layout

## Project Structure

```
KursKayitSistemi/
├── Controllers/        Account, Admin, Basvuru (applications), Home, Kurs (courses)
├── Models/             AppDbContext, Kurs, Ogrenci (student), Egitmen (instructor), Basvuru
├── ViewModels/         KursBasvuruViewModel
├── Views/              Razor views per controller + shared layout
├── Migrations/         EF Core schema history
└── appsettings.json    Connection string
```

## Data Model

| Entity | Purpose |
|---|---|
| `Kurs` | A course offered in the catalogue |
| `Egitmen` | An instructor who can be assigned to courses |
| `Ogrenci` | A registered student |
| `Basvuru` | A student's application to a course |

## Getting Started

**Requirements:** [.NET SDK 10.0+](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/kutsibalci/Course-Registration-System.git
cd Course-Registration-System/KursKayitSistemi

dotnet restore
dotnet ef database update     # creates KursSistemi.db from the migrations
dotnet run
```

The app starts on the URL printed in the console (see `Properties/launchSettings.json`).

## Notes

Built as a learning project to work through the full ASP.NET Core MVC stack — routing,
controllers and view models, EF Core migrations, and separating a public area from an
authenticated admin area.

---

<p align="center"><sub>Built by <a href="https://github.com/kutsibalci">Hüseyin Kutsi Balcı</a></sub></p>
