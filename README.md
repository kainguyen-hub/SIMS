# SIMS - Student Information Management System

## Prerequisites
- .NET 8 SDK (8.0.428 or later in the 8.x line)
- SQL Server Express with the `SimsDB` database
- Visual Studio 2026 or Developer PowerShell

## Configuration
Set these environment variables before starting the application. Values are intentionally not stored in source files:

```powershell
$env:ConnectionStrings__SimsDb = '<SQL Server connection string kept in the environment only>'
$env:Seed__AdminEmail = 'admin@example.com'
$env:Seed__AdminPassword = 'change-this-password'
```

The application reads the database connection from `ConnectionStrings__SimsDb` and creates the admin account from the two seed variables. Use `-C` with every `sqlcmd` command because the SQL Server certificate is self-signed.

## Run
1. Add and apply the grading migration with `dotnet ef migrations add AddEnrollmentGrade -p src/SIMS.Infrastructure -s src/SIMS.Web`, then run `dotnet ef database update -p src/SIMS.Infrastructure -s src/SIMS.Web`.
2. Press F5 in Visual Studio, or run `dotnet run --project src/SIMS.Web`.
3. Sign in with the email in `Seed__AdminEmail` and its configured password.

## Solution structure
- `SIMS.Domain` - entities and enums; no infrastructure dependency.
- `SIMS.Application` - DTOs, results, validators, repository contracts, and use cases.
- `SIMS.Infrastructure` - EF Core SQL Server context, Identity, repositories, payment strategies, and seed data.
- `SIMS.Web` - Razor Pages composition root, authorization policies, UI, and static assets.

## Sample import
The sample file is `src/SIMS.Web/wwwroot/samples/students_sample.csv`. It contains 20 fake IT students and the required header order. The import workflow is designed to stream CSV data and validate each row.

## Extending SIMS
- Add a payment method by implementing `IPaymentStrategy` and registering the strategy in infrastructure DI.
- Add a duplicate rule by implementing `IDuplicateStudentStrategy` and selecting its configuration value.
- Add an announcement channel by inserting an `AnnouncementChannel` row.
- Add a page by creating a Razor Page and applying the appropriate authorization policy.

## Error codes
`REQUIRED`, `INVALID_STUDENT_CODE`, `INVALID_NAME`, `INVALID_EMAIL`, `INVALID_DATE`, `STUDENT_CODE_EXISTS`, `PROGRAM_NOT_FOUND`, `COURSE_CODE_EXISTS`, `INVALID_CREDITS`, `COURSE_NOT_FOUND`, `STUDENT_NOT_FOUND`, `COURSE_NOT_IN_PROGRAM`, `ENROLLMENT_EXISTS`, `INVALID_AMOUNT`, `PAYMENT_EXCEEDS_BALANCE`, `PAYMENT_METHOD_NOT_SUPPORTED`, `ENROLLMENT_NOT_FOUND`, `NOT_COURSE_LECTURER`, `INVALID_GRADE`.

## Design notes
All list queries project to DTOs, use `AsNoTracking`, and apply bounded paging. Tuition is calculated in the database query. Payment providers are strategies so new methods do not change the payment service. Identity owns password hashing and lockout behavior. The web layer consumes application contracts and does not access `SimsDbContext` directly.
