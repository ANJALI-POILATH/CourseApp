# Course Management (ASP.NET Core Web API, ADO.NET, SQL Server, AngularJS)

A school system with three roles. **Admin** manages teachers, students and courses. **Teachers** manage courses. **Students** can only view courses.

The Admin login is set under `Admin:Email` and `Admin:Password` in `CourseApp.Api/appsettings.Development.json`; the account is created when the app starts.

## Portal features

Dashboard, classes, course enrollment, attendance, marks, student report and notices. Teachers manage enrollment, attendance and marks only for their own courses; students see only their own report.

## Setup

1. **Database:** open `Database/CourseManagementDB.sql` in SSMS and execute it, then execute `Database/02_PortalFeatures.sql`.
2. **Connection string:** in `CourseApp.Api/appsettings.json` (default: local server, Windows login).
3. **JWT key:** `CourseApp.Api/appsettings.Development.json` is not in Git. After cloning, create it with your own random value of 32+ characters:
   ```json
   { "Jwt": { "Key": "<your-random-key>" }, "Admin": { "Email": "admin@school.local", "Password": "<your-password>" } }
   ```

## Run

- **Visual Studio:** open `CourseApp.sln`, set `CourseApp.Api` as the startup project, pick the **IIS Express** profile and press F5.
- **Deploy to IIS Express from PowerShell:** `.\Deploy-IISExpress.ps1`, then open http://localhost:8085.

## Test

```
dotnet test          # backend: xUnit + Moq
npm install
npm test             # frontend: Jasmine + Karma (needs Chrome)
```

## API

| Method | URL | Who |
|---|---|---|
| POST | /api/auth/register | Anyone |
| POST | /api/auth/login | Anyone |
| GET | /api/courses | Student, Teacher |
| POST | /api/courses | Teacher |
| PUT | /api/courses/{id} | Teacher |
| DELETE | /api/courses/{id} | Teacher |
| GET, POST | /api/users | Admin |
| PUT, DELETE | /api/users/{id} | Admin |

Admin can also use all the course APIs.

## Structure

| Folder | Contents |
|---|---|
| `CourseApp.Api/Controllers` | Request handling and authorization |
| `CourseApp.Api/Data` | ADO.NET repositories (parameterized SQL) |
| `CourseApp.Api/Models` | Entities and request models |
| `CourseApp.Api/Services` | JWT creation |
| `CourseApp.Api/wwwroot` | AngularJS frontend |
| `CourseApp.Tests`, `ClientTests` | Unit tests |

## Database design

`Users (1) ──< Courses (many)` through `Courses.CreatedBy`. The teacher's name is stored only in `Users` and read with a join (normalization). Passwords are stored as salted hashes.

## Known limitation

As the assignment specifies, anyone can choose "Teacher" when registering. A real system would need teacher accounts to be approved.
