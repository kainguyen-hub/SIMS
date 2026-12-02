# SIMS - Student Information Management System

University assignment (BTEC Unit 20). Build exactly the scope described here.
Do not add features, change the architecture, or replace the listed technologies.

## Environment
- Windows, Visual Studio 2026 with GitHub Copilot Agent mode.
- .NET 8 SDK (target net8.0, C# 12). The machine also has .NET 10 SDK; always target net8.0.
- SQL Server Express instance DESKTOP-L9OLF98\SQLEXPRESS, database SimsDB.
- Run shell commands in Developer PowerShell for VS 2026 or Windows PowerShell.

## SQL Server commands
- The SQL Server Express certificate is self-signed. Every sqlcmd command MUST include -C.
  Example: sqlcmd -S "DESKTOP-L9OLF98\SQLEXPRESS" -E -C -Q "SELECT @@VERSION"

## Configuration
- Environment variables (already set, do not change them):
  - ConnectionStrings__SimsDb
  - Seed__AdminEmail
  - Seed__AdminPassword
- Read the connection string with builder.Configuration.GetConnectionString("SimsDb").
- Never use user-secrets. Never write a connection string or password into appsettings.json or any source file.
- appsettings.json may contain only non-secret settings: Logging, AllowedHosts, ImportSettings.

## Stack
- ASP.NET Core Razor Pages. No MVC controllers, no Web API, no Blazor.
- Entity Framework Core 8, Microsoft.EntityFrameworkCore.SqlServer 8.0.*. SQL Server only.
  Never SQLite or UseInMemoryDatabase.
- ASP.NET Core Identity 8 (Microsoft.AspNetCore.Identity.EntityFrameworkCore 8.0.*) with cookie authentication.
- CsvHelper for streaming CSV reads and writes.
- Bootstrap 5 in wwwroot.

## Solution structure
- src/SIMS.Domain: entities, enums. References nothing.
- src/SIMS.Application: use cases, DTOs, validators, Result<T>, interfaces. References SIMS.Domain only.
- src/SIMS.Infrastructure: SimsDbContext, migrations, repositories, Identity, CSV reader and exporter,
  background worker, payment strategies, notification observer, logger. References SIMS.Application.
- src/SIMS.Web: Razor Pages, policies, Program.cs (composition root), wwwroot. References SIMS.Application and SIMS.Infrastructure.

Dependency rule: Web calls Application only and never uses SimsDbContext directly.
Application defines interfaces. Infrastructure implements them.

Do NOT create tests/ folders or test projects in this run. Testing is done by the team later.

## Domain model
- Program: ProgramId, ProgramCode (unique, max 20), ProgramName (max 200), TuitionFeePerCredit (decimal 18,2, > 0).
- Student: StudentId, StudentCode (unique, max 20), FirstName, LastName (max 100), Email (max 256),
  DateOfBirth (date), ProgramId (FK), ApplicationUserId (nullable, unique).
- Lecturer: LecturerId, StaffNumber (unique, max 20), FirstName, LastName, Email, ApplicationUserId (nullable, unique).
- AdminProfile: AdminProfileId, StaffNumber (unique, max 20), FirstName, LastName, ApplicationUserId (unique).
- Course: CourseId, CourseCode (unique, max 20), CourseName (max 200), Credits (int, 1 to 10),
  ProgramId (FK), LecturerId (FK, nullable).
- Enrollment: EnrollmentId, StudentId (FK), CourseId (FK), EnrolledAt (UTC). Unique (StudentId, CourseId).
- Payment: PaymentId, StudentId (FK), Amount (decimal, > 0), Method (Cash, BankTransfer, Momo),
  Status (Pending, Succeeded, Failed), PaidAt (UTC, nullable), ProviderReference (max 100, nullable),
  Message (max 500), RecordedByUserId.
- AnnouncementChannel: ChannelId, Name (unique, max 50). Seed: All, Student, Lecturer.
- ChannelSubscription: SubscriptionId, ApplicationUserId, ChannelId (FK). Unique (ApplicationUserId, ChannelId).
- Announcement: AnnouncementId, ChannelId (FK), Title (max 200), Body (max 4000), CreatedAt (UTC), CreatedByUserId.
- Notification: NotificationId, RecipientUserId, AnnouncementId (FK), CreatedAt (UTC), IsRead. Index (RecipientUserId, IsRead).
- ImportJob: JobId, FileName (max 260), Status (Pending, Processing, Completed, CompletedWithErrors, Failed, Cancelled),
  TotalRows, SuccessRows, FailedRows, CreatedAt (UTC), FinishedAt (UTC, nullable), CreatedByUserId, ErrorMessage (max 1000, nullable).
- ImportError: ErrorId, JobId (FK, cascade delete), RowNumber, ErrorCode (max 50), ErrorMessage (max 500). Index JobId.
- ApplicationUser : IdentityUser. Roles: Admin, Lecturer, Student.

## Business rules
- Register student: StudentCode required, letters and digits, unique (error code STUDENT_CODE_EXISTS).
  FirstName and LastName required (message "Thông tin bắt buộc"); letters and spaces only (message "Tên không hợp lệ").
- Course: CourseCode unique. CourseName required (message "Thông tin bắt buộc"). Admin assigns a Lecturer.
- Enrollment: reject if the course does not exist (COURSE_NOT_FOUND), belongs to another program (COURSE_NOT_IN_PROGRAM),
  or the pair already exists (ENROLLMENT_EXISTS).
- Tuition balance = sum of (Credits × TuitionFeePerCredit) over the student's enrollments minus Succeeded payments.
  Compute it in one database query. Payment must be > 0 and not exceed the balance (PAYMENT_EXCEEDS_BALANCE).
  A student pays only for themselves. Admin can pay for any student.
- Roles: Admin manages everything. Lecturer sees only students enrolled in courses they teach.
  Student sees only their own profile, courses, payments, and notifications. Enforce these rules in the Application layer.
  Unauthorized access returns HTTP 403. Anonymous access redirects to /Account/Login.
- Payments (Strategy): IPaymentStrategy with CashPaymentStrategy, BankTransferPaymentStrategy, MomoPaymentStrategy.
  Mock providers return a fixed success. Success message: "Thanh toán học phí thành công qua {service name}".
- Announcements (Observer): Admin publishes to a channel. Users subscribe and unsubscribe to channels.
  AnnouncementPublisher is the subject. NotificationObserver creates one Notification per subscriber.
- AppLogger (Singleton): private constructor, Lazy<AppLogger> exposed as Instance, NOT registered in DI.
  Writes logs/app-yyyyMMdd.log with Info, Warning, Error levels. Never log passwords or personal data.
- CSV import: Admin only. Stream with CsvHelper, never load the whole file. Required header, in this order:
  StudentCode,FirstName,LastName,Email,DateOfBirth,ProgramCode (dates yyyy-MM-dd).
  Flow: upload, ImportJob Pending, bounded Channel<Guid>, ImportWorker (BackgroundService) sets Processing,
  validates each row, detects duplicates in the file (HashSet) and in the database (per batch),
  saves in batches (ImportSettings:BatchSize, default 1000), records ImportError per bad row,
  updates counters, sets the final status. Support cancellation by JobId.
  Duplicate strategies: SkipDuplicateStrategy and UpdateDuplicateStrategy, chosen by ImportSettings:DuplicateStrategy.
  Final status: Cancelled, Failed (bad header or database error), CompletedWithErrors (FailedRows > 0), or Completed.
  Example: 10 valid rows and 2 invalid rows give CompletedWithErrors.
  A database error must not crash the app: roll back the batch, mark the job Failed, log it, continue.
- CSV export: Admin exports all students. Lecturer exports students in their courses. Write directly to the response stream.

## Coding standards
- SOLID: one responsibility per class, constructor injection, small interfaces.
- No concrete class creation inside Application or Web, except DTOs, entities, and Result<T>.
- Business errors return Result<T> with a stable error code and an English message. No exceptions for business errors.
- All user-facing text and business error messages must be in English. Error codes remain stable.
- async/await for all I/O. Pass CancellationToken where it applies.
- Read queries use AsNoTracking and project to DTOs. Never return entities to the UI.
- All lists are paged with Skip and Take. Default page size 20, maximum 100.
- Names: classes are nouns, methods are verbs, PascalCase for types and members, camelCase for locals.
- No magic numbers or repeated strings. Use constants or options classes.
- Comments explain why (business rules), not what the code does.
- Write your own validator classes. No third-party validation libraries.

## Working rules
- Build the whole application in one run, phase by phase, without stopping between phases.
- Run dotnet build after each phase. Fix errors yourself, up to 3 attempts per phase. Stop only if a phase still fails.
- Do not create or modify any file until the database connection check passes.
- Do not write secrets into any file.
- At the end, report: final folder tree, build result, migration output, completed features, and how to run the app.

## Out of scope
- XML and Excel import or export.
- Playwright or other end-to-end tests.
- Mobile or desktop clients.
- Real student data or real secrets.