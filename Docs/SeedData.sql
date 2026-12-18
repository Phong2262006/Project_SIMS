-- SEED DATA FOR THE SIMS PROJECT
-- Note: The password hashes below are placeholders representing 'Admin@123', 'Faculty@123', and 'Student@123'. 
-- In a real application, use ASP.NET Core Identity UserManager to seed users instead of raw SQL.

USE [SIMSDb];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Add Roles
INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp]) 
VALUES 
(NEWID(), 'Administrator', 'ADMINISTRATOR', NEWID()),
(NEWID(), 'Faculty', 'FACULTY', NEWID()),
(NEWID(), 'Student', 'STUDENT', NEWID());

-- 2. Add Departments
DECLARE @DeptId UNIQUEIDENTIFIER = NEWID();
INSERT INTO [Departments] ([Id], [Code], [Name], [Description], [CreatedAt], [IsDeleted])
VALUES 
(@DeptId, 'SE', 'Software Engineering', 'Software Engineering Department', GETUTCDATE(), 0);

-- 3. Add Courses
DECLARE @CourseId UNIQUEIDENTIFIER = NEWID();
INSERT INTO [Courses] ([Id], [Code], [Title], [Description], [Credits], [DepartmentId], [CreatedAt], [IsDeleted])
VALUES 
(@CourseId, 'PRN211', 'Basic Cross-Platform Application Programming With .NET', 'Introduction to C# application programming', 3, @DeptId, GETUTCDATE(), 0);

-- 4. Add Semesters
DECLARE @SemId UNIQUEIDENTIFIER = NEWID();
INSERT INTO [Semesters] ([Id], [Name], [StartDate], [EndDate], [IsActive], [CreatedAt], [IsDeleted])
VALUES 
(@SemId, 'Fall 2026', '2026-09-01', '2026-12-31', 1, GETUTCDATE(), 0);

PRINT 'Seed data completed successfully.';
