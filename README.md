# ChatRoom Legacy Code Exam

Solution to the *Working with Legacy Code* exam: the SoftUni ChatRoom
ASP.NET Core application, upgraded to .NET 10, refactored into a service layer
and extended with room membership management.

| | |
| --- | --- |
| **Student** | _First Last_ <!-- TODO: fill in your name --> |
| **Class** | _Class_ <!-- TODO: fill in your class --> |
| **Exam instructions** | [docs/05.Working-with-Legacy-Code-Exam.docx](docs/05.Working-with-Legacy-Code-Exam.docx) |

## Requirements

- **.NET 10 SDK** (10.0.100 or newer; developed and tested with 10.0.402).
  Check with `dotnet --list-sdks`.
- **SQL Server**. Windows: SQL Server Express **LocalDB**, which is installed
  with Visual Studio (instance `MSSQLLocalDB`). Other systems: any local SQL
  Server instance, for example in Docker.
- An IDE that supports .NET 10 (Visual Studio 2026, Rider or VS Code with
  C# Dev Kit), or just the .NET CLI.

## Local database setup

The connection string is in `ChatRoom.WebApp/appsettings.json`:

```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true"
```

- **LocalDB (Windows):** nothing to configure. If needed, start the instance
  with `sqllocaldb start MSSQLLocalDB`.
- **Another SQL Server instance:** change the connection string, for example
  `Server=localhost,1433;Database=ChatRoom;User Id=sa;Password=<your password>;TrustServerCertificate=True;MultipleActiveResultSets=true`.
  Do not commit real passwords. Keep them in user secrets
  (`dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<value>" --project ChatRoom.WebApp`).

The project does not use migrations. On startup the application calls
`EnsureCreated`, which creates the `ChatRoom` database with all tables and the
seed data if it does not exist. No `dotnet ef` command is needed.

> If a database named `ChatRoom` already exists from another project or an
> older version, `EnsureCreated` leaves it unchanged. Drop it first, e.g.
> `sqlcmd -S "(localdb)\mssqllocaldb" -Q "DROP DATABASE ChatRoom"`.

## Run and test

From the solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Open the URL printed by the application. The launch profile uses
`https://localhost:13369` and `http://localhost:13370`.

The tests use the Entity Framework Core **InMemory** provider (`TestDb` in
`ChatRoom.Tests.Common`) and do not need SQL Server.

### Demonstration accounts

The seed creates these accounts. The password is the same as the username:

| Username | Password | Seeded rooms |
| --- | --- | --- |
| guest | guest | owns *Our Journey to London*, member of *Informatics University Group* |
| guest2 | guest2 | owns *Informatics University Group*, member of *Our Journey to London* |
| maria | maria | no rooms (use her to try **Add** / **Remove** members) |

Newly registered users need a password of at least 6 characters.

## Changes

### 1. Upgrade to .NET 10 LTS

All five projects now target `net10.0`. Package changes:

| Package | Before | After |
| --- | --- | --- |
| Microsoft.EntityFrameworkCore (+ SqlServer, Tools) | 6.0.11 | 10.0.15 |
| Microsoft.EntityFrameworkCore.InMemory | 7.0.0 (did not match EF Core 6) | 10.0.15 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore / Identity.UI | 6.0.11 | 10.0.15 |
| Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore | 6.0.11 | 10.0.15 |
| Microsoft.AspNetCore.Identity | 2.2.0 | removed (obsolete; Identity comes from Identity.EntityFrameworkCore) |
| Microsoft.EntityFrameworkCore.SqlServer in `ChatRoom.Data` | 6.0.11 | removed (only the web app uses SQL Server) |
| Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation | 6.0.11 | removed (was never enabled) |
| Microsoft.VisualStudio.Web.CodeGeneration.Design | 6.0.10 | removed (scaffolding tool only) |
| Microsoft.NET.Test.Sdk | 17.1.0 | 18.12.0 |
| NUnit / NUnit3TestAdapter / NUnit.Analyzers | 3.13.3 / 4.2.1 / 3.3.0 | 4.6.1 / 5.2.0 / 4.15.0 |
| coverlet.collector | 3.1.2 | 6.0.4 |
| Moq | 4.18.3 | removed (unused) |

Other upgrade fixes:
- `Database.EnsureCreated()` moved out of the `ApplicationDbContext`
  constructor, so it no longer runs on every request. It now runs once,
  asynchronously, at startup in `Program.cs`.
- Removed an unused `Microsoft.AspNetCore.Razor.Language` using from the
  Register page.
- Fixed the copied `UserSecretsId` (`TaskBoard` → `ChatRoom`).

### 2. Service layer

- The models moved from `ChatRoom.WebApp/Models` to
  `ChatRoom.Services/Models/{ChatRoom,Home,Message}` under the namespaces the
  service files expected (`ChatRoom.Services.Models.*`).
- New service models: `UserModel`, so views no longer receive `ChatUser`
  entities, and `MembershipResult`, the outcome of add/remove operations.
- `IChatService`, `IHomeService`, `IMessageService` and `IUserService` are
  implemented and registered in DI (`AddScoped`).
- Controllers use only the service interfaces and no longer touch
  `ApplicationDbContext`. They still handle validation, authorization checks
  and HTTP responses.
- `WebApp` and `Tests` reference `ChatRoom.Services`.

### 3. Asynchronous database access

All queries and saves use `ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`,
`FindAsync` and `SaveChangesAsync`. Async runs through the service contracts
and controller actions, without `Task.Run`, `.Result` or `.Wait()`.

### 4. Room membership management

- **Add User:** lists only users who are not members of the room. The POST adds
  the selected user and rejects duplicates.
- **Remove User:** new GET/POST actions and a `RemoveUser.cshtml` view. The view
  lists room members except the owner, who cannot be removed.
- Only the room owner can open these pages or post to them. A missing room or
  user returns 404, a non-owner gets 401 and an invalid request gets 400. Data
  is not changed in any of these cases.
- After a successful change the user is redirected to the room details page
  with the updated member list.

### 5. Bug fixes

- Messages could be posted to any room by any logged-in user. Now only members
  can post, and a missing room returns 404 instead of a database error.
- The details page no longer runs a query inside another query, and messages
  are shown in the order they were sent.
- Creating a room saves the room and the owner's membership in one
  `SaveChanges` call.
- Fixed a JavaScript error on the details page of a room without messages, and
  fixed invalid HTML (`</input>`, unclosed `<p>`, `.bg-light`).
- POST actions validate the anti-forgery token. Added an `Error400` page.

### 6. Tests

23 NUnit tests in `ChatRoom.Tests`. All inherit `UnitTestsBase` and use
`TestDb`. Assertions read the data back through a separate `DbContext`, so
they check what was actually saved. The tests cover:

- room details (including messages and members), creation, deletion and
  editing, and missing rooms;
- a user's rooms;
- message creation;
- users available to add and to remove;
- successful add and remove, duplicate add, missing room or user, a user who
  is not a member, removing the owner, and a non-owner managing another
  user's room.

`TestDb` now uses a GUID for the in-memory database name, so tests cannot
share a database.

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. Existing third-party license files
are retained in `ChatRoom.WebApp/wwwroot/lib`.
