# Student Query Management System (SQMS)

A role-based ASP.NET Core MVC web application with a REST API, where university students submit queries (fees, results, admissions, hostel, timetable) to the right department and follow them until they are resolved.

| | |
|---|---|
| **Course** | Visual Programming |
| **Author** | Hooriya Aamir (09-131242-108) |
| **Submission deadline** | 21 December 2026 |
| **Assignments** | Assignment 3 – MVC web application · Assignment 4 – Web API + Postman tests |

---

## Features

### Student
- Register and log in
- Submit a query with title, category, description and priority
- See only your own queries and the full conversation
- Edit or delete a query while it is still **Submitted**
- Send follow-up messages
- Reopen a **Resolved** query (once) or close it

### Staff
- See queries of **their own department** only
- Filter by status and priority
- Reply to students and add **internal notes** (hidden from students)
- Update the query status
- See the number of open department queries on the home page

### Administrator
- Dashboard with queries per status and per department
- Create, edit and deactivate users
- Manage departments and categories
- View all queries, assign them to a department or staff member, and close them

### Query workflow

`Submitted → Assigned → In Progress → Resolved → Closed`

### Security
- Cookie authentication with role-based `[Authorize]`
- Passwords stored as salted hashes (ASP.NET Core `PasswordHasher`)
- Data annotations, `ModelState` checks and anti-forgery tokens on every form
- Ownership and department checks on every query (students and staff cannot see other people's data)
- No passwords or secrets in the source code

---

## Tech stack

- ASP.NET Core MVC (.NET 8), Razor views, Bootstrap 5
- Entity Framework Core 8 (code first, migrations) with SQL Server / LocalDB
- ASP.NET Core Web API (cookie authentication) tested with Postman

---

## Project structure

```
SQMS/
├── Api/             REST controllers (AuthController, QueriesController)
├── Controllers/     MVC controllers (Account, Home, Student, Staff, Admin)
├── DTOs/            Data transfer objects used by the API
├── Data/            ApplicationDbContext and DbSeeder
├── Migrations/      EF Core migrations
├── Models/          Entities: User, Department, QueryCategory, Query, QueryResponse
├── Services/        Helper classes
├── ViewModels/      View models for the MVC pages
├── Views/           Razor views
├── wwwroot/         CSS, JavaScript and libraries
├── Program.cs       Application start-up and configuration
└── SQMS.sln
```

### Database

Five tables: **Users**, **Departments**, **QueryCategories**, **Queries**, **QueryResponses**
(a department has many staff and queries; a student has many queries; a query has many responses).

---

## Getting started

### Requirements
- Visual Studio 2022 with the **ASP.NET and web development** workload
- .NET 8 SDK
- SQL Server LocalDB (installed with Visual Studio)

### 1. Clone the repository

```bash
git clone https://github.com/hewriya/Student_Query_Managment_System.git
cd Student_Query_Managment_System
```

### 2. Set the seed passwords (important)

The sample accounts are created on the first start. Their passwords are read from environment variables so that no password is stored in the code. **If a variable is missing, a random password is generated and you will not be able to log in.**

Windows (PowerShell):

```powershell
setx SQMS_ADMIN_PASSWORD   "Admin@123"
setx SQMS_STAFF_PASSWORD   "Staff@123"
setx SQMS_STUDENT_PASSWORD "Student@123"
```

Close and reopen Visual Studio afterwards so it sees the new variables. Use your own passwords if you prefer.

> If the accounts were already created with a random password, drop the database (`Drop-Database` in the Package Manager Console) and run the application again.

### 3. Check the connection string

`appsettings.json` uses LocalDB by default:

```
Server=(localdb)\MSSQLLocalDB;Database=SqmsDB;Trusted_Connection=True;TrustServerCertificate=True
```

### 4. Run

1. Open `SQMS.sln` in Visual Studio.
2. Press **F5**. The database is created and migrated automatically and `DbSeeder` adds the sample data.
   (You can also run `Update-Database` in the Package Manager Console.)
3. The `https` profile opens `https://localhost:7254`.

### Sample accounts

| Role | Email | Password |
|---|---|---|
| Administrator | `admin@sqms.edu` | value of `SQMS_ADMIN_PASSWORD` |
| Staff (one per department) | `staff.accounts@sqms.edu`, `staff.examinations@sqms.edu`, `staff.admissions@sqms.edu`, `staff.hostel@sqms.edu` | value of `SQMS_STAFF_PASSWORD` |
| Student | `student@sqms.edu` | value of `SQMS_STUDENT_PASSWORD` |

New students can also register on the **Register** page.

---

## REST API

Base address: the address of the running application, for example `https://localhost:7254`.
The API uses the same cookie authentication as the web pages: call `POST /api/auth/login` first and keep the cookie (Postman does this automatically).

| Method | Endpoint | Roles | Description |
|---|---|---|---|
| POST | `/api/auth/login` | everyone | Log in with `username` (email) and `password` |
| GET | `/api/queries?status=&priority=` | Staff, Admin | List queries (staff see only their department) |
| GET | `/api/queries/{id}` | Student, Staff, Admin | Query with its conversation (students: own queries only) |
| POST | `/api/queries` | Student | Create a query |
| PUT | `/api/queries/{id}/status` | Staff, Admin | Change the status |
| POST | `/api/queries/{id}/responses` | Student, Staff | Add a reply |
| DELETE | `/api/queries/{id}` | Admin | Delete a query |

Typical status codes: `200`, `201`, `204`, `400`, `401`, `403`, `404`.

### Postman

1. Import `SQMS API.postman_collection.json` and `SQMS Local.postman_environment.json`.
2. Select the **SQMS Local** environment and set `baseUrl` (for example `https://localhost:7254`).
3. Start the application, then run the collection with the **Collection Runner**. It contains 20 requests (success and failure cases for every endpoint) with automated tests.

---

## Author

**Hooriya Aamir** – Visual Programming, Assignments 3 and 4
