/* School portal tables. Run after CourseManagementDB.sql. Safe to run more than once. */
USE CourseManagementDB;
GO

IF OBJECT_ID('dbo.Classes', 'U') IS NULL
CREATE TABLE dbo.Classes
(
    ClassId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Classes PRIMARY KEY,
    Name    NVARCHAR(50) NOT NULL CONSTRAINT UQ_Classes_Name UNIQUE
);
GO

-- A student belongs to at most one class.
IF COL_LENGTH('dbo.Users', 'ClassId') IS NULL
    ALTER TABLE dbo.Users ADD ClassId INT NULL
        CONSTRAINT FK_Users_Classes REFERENCES dbo.Classes (ClassId) ON DELETE SET NULL;
GO

-- The teacher who takes the course.
IF COL_LENGTH('dbo.Courses', 'TeacherId') IS NULL
    ALTER TABLE dbo.Courses ADD TeacherId INT NULL
        CONSTRAINT FK_Courses_Teacher REFERENCES dbo.Users (UserId);
GO

-- Courses a teacher had already created are assigned to that teacher.
UPDATE c SET TeacherId = c.CreatedBy
FROM dbo.Courses c
INNER JOIN dbo.Users u ON u.UserId = c.CreatedBy
WHERE c.TeacherId IS NULL AND u.Designation = 'Teacher';
GO

-- Many-to-many between students and courses.
IF OBJECT_ID('dbo.Enrollments', 'U') IS NULL
CREATE TABLE dbo.Enrollments
(
    EnrollmentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Enrollments PRIMARY KEY,
    StudentId    INT NOT NULL CONSTRAINT FK_Enrollments_Users REFERENCES dbo.Users (UserId) ON DELETE CASCADE,
    CourseId     INT NOT NULL CONSTRAINT FK_Enrollments_Courses REFERENCES dbo.Courses (CourseId) ON DELETE CASCADE,
    CONSTRAINT UQ_Enrollments UNIQUE (StudentId, CourseId)
);
GO

IF OBJECT_ID('dbo.Attendance', 'U') IS NULL
CREATE TABLE dbo.Attendance
(
    EnrollmentId   INT  NOT NULL CONSTRAINT FK_Attendance_Enrollments REFERENCES dbo.Enrollments (EnrollmentId) ON DELETE CASCADE,
    AttendanceDate DATE NOT NULL,
    IsPresent      BIT  NOT NULL,
    CONSTRAINT PK_Attendance PRIMARY KEY (EnrollmentId, AttendanceDate)
);
GO

IF OBJECT_ID('dbo.Marks', 'U') IS NULL
CREATE TABLE dbo.Marks
(
    EnrollmentId INT          NOT NULL CONSTRAINT FK_Marks_Enrollments REFERENCES dbo.Enrollments (EnrollmentId) ON DELETE CASCADE,
    ExamName     NVARCHAR(50) NOT NULL,
    Score        DECIMAL(6,2) NOT NULL,
    MaxScore     DECIMAL(6,2) NOT NULL,
    CONSTRAINT PK_Marks PRIMARY KEY (EnrollmentId, ExamName),
    CONSTRAINT CK_Marks_Score CHECK (MaxScore > 0 AND Score >= 0 AND Score <= MaxScore)
);
GO

IF OBJECT_ID('dbo.Notices', 'U') IS NULL
CREATE TABLE dbo.Notices
(
    NoticeId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notices PRIMARY KEY,
    Title    NVARCHAR(150)  NOT NULL,
    Body     NVARCHAR(2000) NOT NULL,
    PostedBy INT            NOT NULL CONSTRAINT FK_Notices_Users REFERENCES dbo.Users (UserId),
    PostedAt DATETIME2      NOT NULL CONSTRAINT DF_Notices_PostedAt DEFAULT SYSUTCDATETIME()
);
GO
