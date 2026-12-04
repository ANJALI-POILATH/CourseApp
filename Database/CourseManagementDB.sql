/* Course Management database. Open in SSMS and press F5. Safe to run more than once. */
IF DB_ID('CourseManagementDB') IS NULL
    CREATE DATABASE CourseManagementDB;
GO
USE CourseManagementDB;
GO

IF OBJECT_ID('dbo.Users', 'U') IS NULL
CREATE TABLE dbo.Users
(
    UserId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Name         NVARCHAR(100) NOT NULL,
    DateOfBirth  DATE          NOT NULL,
    Designation  NVARCHAR(10)  NOT NULL CONSTRAINT CK_Users_Designation CHECK (Designation IN ('Teacher', 'Student')),
    Email        NVARCHAR(256) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash NVARCHAR(500) NOT NULL
);
GO

IF OBJECT_ID('dbo.Courses', 'U') IS NULL
CREATE TABLE dbo.Courses
(
    CourseId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Courses PRIMARY KEY,
    CourseCode  NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Courses_Code UNIQUE,
    Title       NVARCHAR(150) NOT NULL,
    Description NVARCHAR(500) NULL,
    Credits     INT           NOT NULL CONSTRAINT CK_Courses_Credits CHECK (Credits BETWEEN 1 AND 10),
    CreatedBy   INT           NOT NULL CONSTRAINT FK_Courses_Users REFERENCES dbo.Users (UserId)
);
GO

-- Allow the Admin role (also upgrades a database created by an earlier version of this script).
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_Users_Designation' AND definition LIKE '%Admin%')
BEGIN
    ALTER TABLE dbo.Users DROP CONSTRAINT CK_Users_Designation;
    ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_Designation
        CHECK (Designation IN ('Admin', 'Teacher', 'Student'));
END
GO

/* Handy queries for SSMS */
-- Join: every course with the teacher who created it
SELECT c.CourseCode, c.Title, c.Credits, u.Name AS CreatedByName
FROM dbo.Courses c
INNER JOIN dbo.Users u ON u.UserId = c.CreatedBy;

-- Subquery: teachers who have not created any course yet
SELECT Name, Email
FROM dbo.Users
WHERE Designation = 'Teacher'
  AND UserId NOT IN (SELECT CreatedBy FROM dbo.Courses);
GO
