-- ============================================================================
-- SCHOLAR TRANSPORT DATABASE SCRIPT (UPDATED)
-- Solution: ScholarTranp0rt
-- Target Engine: Microsoft SQL Server (SSMS compatible)
--
-- Business Rules Addressed:
-- 1. Each student is linked to only one parent (Parents 1 : N Students).
-- 2. Each parent can have many students.
-- 3. Each student has one school (Schools 1 : N Students).
-- 4. Each student has one address (Addresses 1 : 1 Students via UNIQUE AddressID).
-- 5. Driver drives to many schools (Drivers M : N Schools via DriverSchools junction).
-- 6. Admin manages many parents (Admins 1 : N Parents).
-- 7. Admin manages many students (Admins 1 : N Students).
-- 8. For now, the admin is also the driver (modeled flexibly via Users + Drivers tables).
-- ============================================================================

USE master;
GO

-- 1. CREATE DATABASE
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ScholarTransportDB')
BEGIN
    CREATE DATABASE ScholarTransportDB;
    PRINT 'Database [ScholarTransportDB] created successfully.';
END
ELSE
BEGIN
    PRINT 'Database [ScholarTransportDB] already exists.';
END
GO

USE ScholarTransportDB;
GO

-- ============================================================================
-- 2. DROP EXISTING OBJECTS (SAFE RE-RUNNABLE SCRIPT)
-- ============================================================================
IF OBJECT_ID('dbo.vw_StudentTransportRoster', 'V') IS NOT NULL DROP VIEW dbo.vw_StudentTransportRoster;
IF OBJECT_ID('dbo.vw_DriverSchoolManifest', 'V') IS NOT NULL DROP VIEW dbo.vw_DriverSchoolManifest;

IF OBJECT_ID('dbo.Students', 'U') IS NOT NULL DROP TABLE dbo.Students;
IF OBJECT_ID('dbo.Addresses', 'U') IS NOT NULL DROP TABLE dbo.Addresses;
IF OBJECT_ID('dbo.Parents', 'U') IS NOT NULL DROP TABLE dbo.Parents;
IF OBJECT_ID('dbo.DriverSchools', 'U') IS NOT NULL DROP TABLE dbo.DriverSchools;
IF OBJECT_ID('dbo.Vehicles', 'U') IS NOT NULL DROP TABLE dbo.Vehicles; -- Clean up if previous version existed
IF OBJECT_ID('dbo.Drivers', 'U') IS NOT NULL DROP TABLE dbo.Drivers;
IF OBJECT_ID('dbo.Schools', 'U') IS NOT NULL DROP TABLE dbo.Schools;
IF OBJECT_ID('dbo.Users', 'U') IS NOT NULL DROP TABLE dbo.Users;
GO

-- ============================================================================
-- 3. CREATE TABLES
-- ============================================================================

-- Table: Users (Handles authentication & core profile for Admins, Drivers)
-- Solves Rule: "For now admin is also the driver" (A user can have IsAdmin=1 AND IsDriver=1)
CREATE TABLE dbo.Users (
    UserID INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PhoneNumber NVARCHAR(20) NOT NULL,
    PasswordHash NVARCHAR(255) NULL,
    IsAdmin BIT NOT NULL CONSTRAINT DF_Users_IsAdmin DEFAULT (0),
    IsDriver BIT NOT NULL CONSTRAINT DF_Users_IsDriver DEFAULT (0),
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

-- Table: Drivers (References Users table)
CREATE TABLE dbo.Drivers (
    DriverID INT IDENTITY(1,1) CONSTRAINT PK_Drivers PRIMARY KEY,
    UserID INT NOT NULL CONSTRAINT UQ_Drivers_UserID UNIQUE,
    IsAvailable BIT NOT NULL CONSTRAINT DF_Drivers_IsAvailable DEFAULT (1),
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Drivers_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Drivers_Users FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID) ON DELETE CASCADE
);
GO

-- Table: Schools
CREATE TABLE dbo.Schools (
    SchoolID INT IDENTITY(1,1) CONSTRAINT PK_Schools PRIMARY KEY,
    SchoolName NVARCHAR(150) NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Schools_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

-- Table: DriverSchools (Junction table)
-- Solves Rule: "Driver drives to many schools"
CREATE TABLE dbo.DriverSchools (
    DriverSchoolID INT IDENTITY(1,1) CONSTRAINT PK_DriverSchools PRIMARY KEY,
    DriverID INT NOT NULL,
    SchoolID INT NOT NULL,
    TripType NVARCHAR(20) NOT NULL CONSTRAINT DF_DriverSchools_TripType DEFAULT 'Both'
        CONSTRAINT CK_DriverSchools_TripType CHECK (TripType IN ('Morning', 'Afternoon', 'Both')),
    AssignedDate DATE NOT NULL CONSTRAINT DF_DriverSchools_AssignedDate DEFAULT CAST(SYSUTCDATETIME() AS DATE),
    IsActive BIT NOT NULL CONSTRAINT DF_DriverSchools_IsActive DEFAULT (1),
    CONSTRAINT UQ_Driver_School UNIQUE (DriverID, SchoolID),
    CONSTRAINT FK_DriverSchools_Drivers FOREIGN KEY (DriverID) REFERENCES dbo.Drivers(DriverID) ON DELETE CASCADE,
    CONSTRAINT FK_DriverSchools_Schools FOREIGN KEY (SchoolID) REFERENCES dbo.Schools(SchoolID) ON DELETE CASCADE
);
GO

-- Table: Parents
-- Solves Rule: "Admin manages many parents"
CREATE TABLE dbo.Parents (
    ParentID INT IDENTITY(1,1) CONSTRAINT PK_Parents PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    PhoneNumber NVARCHAR(20) NOT NULL,
    AlternativePhoneNumber NVARCHAR(20) NULL,
    Email NVARCHAR(100) NOT NULL CONSTRAINT UQ_Parents_Email UNIQUE,
    Relationship NVARCHAR(30) NOT NULL CONSTRAINT DF_Parents_Relationship DEFAULT 'Parent', -- Mother, Father, Guardian
    ManagedByAdminID INT NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Parents_IsActive DEFAULT (1),
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Parents_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Parents_Admin FOREIGN KEY (ManagedByAdminID) REFERENCES dbo.Users(UserID)
);
GO

-- Table: Addresses (Each student has one address)
CREATE TABLE dbo.Addresses (
    AddressID INT IDENTITY(1,1) CONSTRAINT PK_Addresses PRIMARY KEY,
    StreetAddress NVARCHAR(255) NOT NULL,
    Suburb NVARCHAR(100) NOT NULL,
    City NVARCHAR(100) NOT NULL,
    PickupNotes NVARCHAR(500) NULL, -- e.g. "Security gate code #9876, wait at white fence"
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Addresses_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

-- Table: Students
-- Solves Rules:
-- 1. "Each student is linked to only one parent but each parent can have many students" (FK ParentID)
-- 2. "Each student has one school" (FK SchoolID)
-- 3. "Each student has one address" (FK AddressID + UNIQUE constraint)
-- 4. "Admin manages many students" (FK ManagedByAdminID)
CREATE TABLE dbo.Students (
    StudentID INT IDENTITY(1,1) CONSTRAINT PK_Students PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    DateOfBirth DATE NULL,
    Grade NVARCHAR(20) NULL,
    EmergencyContactNumber NVARCHAR(20) NULL,
    ParentID INT NOT NULL,
    SchoolID INT NOT NULL,
    AddressID INT NOT NULL CONSTRAINT UQ_Students_AddressID UNIQUE, -- Enforces strictly 1 address per student
    ManagedByAdminID INT NOT NULL,
    PickupTime TIME(0) NULL,
    DropoffTime TIME(0) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Students_IsActive DEFAULT (1),
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Students_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Students_Parents FOREIGN KEY (ParentID) REFERENCES dbo.Parents(ParentID),
    CONSTRAINT FK_Students_Schools FOREIGN KEY (SchoolID) REFERENCES dbo.Schools(SchoolID),
    CONSTRAINT FK_Students_Addresses FOREIGN KEY (AddressID) REFERENCES dbo.Addresses(AddressID),
    CONSTRAINT FK_Students_Admin FOREIGN KEY (ManagedByAdminID) REFERENCES dbo.Users(UserID)
);
GO

-- ============================================================================
-- 4. INDEXES FOR PERFORMANCE
-- ============================================================================
CREATE NONCLUSTERED INDEX IX_Students_ParentID ON dbo.Students(ParentID);
CREATE NONCLUSTERED INDEX IX_Students_SchoolID ON dbo.Students(SchoolID);
CREATE NONCLUSTERED INDEX IX_Students_ManagedByAdminID ON dbo.Students(ManagedByAdminID);
CREATE NONCLUSTERED INDEX IX_Parents_ManagedByAdminID ON dbo.Parents(ManagedByAdminID);
CREATE NONCLUSTERED INDEX IX_DriverSchools_DriverID ON dbo.DriverSchools(DriverID);
CREATE NONCLUSTERED INDEX IX_DriverSchools_SchoolID ON dbo.DriverSchools(SchoolID);
GO

-- ============================================================================
-- 5. USEFUL VIEWS FOR TRANSPORT MANAGEMENT
-- ============================================================================

-- View: Complete Student Transport Roster
CREATE OR ALTER VIEW dbo.vw_StudentTransportRoster
AS
SELECT 
    s.StudentID,
    CONCAT(s.FirstName, ' ', s.LastName) AS StudentFullName,
    s.Grade,
    s.EmergencyContactNumber,
    s.PickupTime,
    s.DropoffTime,
    s.IsActive AS StudentIsActive,
    -- Parent Details
    p.ParentID,
    CONCAT(p.FirstName, ' ', p.LastName) AS ParentFullName,
    p.PhoneNumber AS ParentPhone,
    p.Email AS ParentEmail,
    -- Address Details
    a.AddressID,
    a.StreetAddress AS PickupStreetAddress,
    a.Suburb AS PickupSuburb,
    a.City AS PickupCity,
    a.PickupNotes,
    -- School Details
    sc.SchoolID,
    sc.SchoolName,
    -- Admin Details
    CONCAT(adminUser.FirstName, ' ', adminUser.LastName) AS ManagedByAdminName,
    adminUser.Email AS AdminEmail
FROM dbo.Students s
INNER JOIN dbo.Parents p ON s.ParentID = p.ParentID
INNER JOIN dbo.Addresses a ON s.AddressID = a.AddressID
INNER JOIN dbo.Schools sc ON s.SchoolID = sc.SchoolID
INNER JOIN dbo.Users adminUser ON s.ManagedByAdminID = adminUser.UserID;
GO

-- View: Driver-to-Schools Manifest (Shows schools serviced by driver)
CREATE OR ALTER VIEW dbo.vw_DriverSchoolManifest
AS
SELECT 
    d.DriverID,
    CONCAT(u.FirstName, ' ', u.LastName) AS DriverFullName,
    u.PhoneNumber AS DriverPhone,
    u.Email AS DriverEmail,
    u.IsAdmin AS DriverIsAlsoAdmin,
    d.IsAvailable AS DriverIsAvailable,
    sc.SchoolID,
    sc.SchoolName,
    ds.TripType,
    ds.AssignedDate,
    ds.IsActive AS RouteIsActive
FROM dbo.Drivers d
INNER JOIN dbo.Users u ON d.UserID = u.UserID
INNER JOIN dbo.DriverSchools ds ON d.DriverID = ds.DriverID
INNER JOIN dbo.Schools sc ON ds.SchoolID = sc.SchoolID;
GO

-- ============================================================================
-- 6. SAMPLE SEED DATA
-- ============================================================================

-- 1. Insert User (Admin who is ALSO Driver)
INSERT INTO dbo.Users (FirstName, LastName, Email, PhoneNumber, PasswordHash, IsAdmin, IsDriver, IsActive)
VALUES 
('David', 'Mthembu', 'admin.david@scholartransport.co.za', '0821234567', 'HASHED_PASSWORD_PLACEHOLDER', 1, 1, 1);

DECLARE @AdminDriverUserID INT = SCOPE_IDENTITY();

-- 2. Insert Driver Profile for the Admin
INSERT INTO dbo.Drivers (UserID, IsAvailable)
VALUES 
(@AdminDriverUserID, 1);

DECLARE @DriverID INT = SCOPE_IDENTITY();

-- 3. Insert Schools (Streamlined)
INSERT INTO dbo.Schools (SchoolName)
VALUES 
('St. Andrews Primary School'),
('Pinelands High School');

DECLARE @School1ID INT = (SELECT SchoolID FROM dbo.Schools WHERE SchoolName = 'St. Andrews Primary School');
DECLARE @School2ID INT = (SELECT SchoolID FROM dbo.Schools WHERE SchoolName = 'Pinelands High School');

-- 4. Link Driver to multiple Schools (Driver drives to many schools)
INSERT INTO dbo.DriverSchools (DriverID, SchoolID, TripType, IsActive)
VALUES 
(@DriverID, @School1ID, 'Both', 1),
(@DriverID, @School2ID, 'Both', 1);

-- 5. Insert Parents (Managed by Admin)
INSERT INTO dbo.Parents (FirstName, LastName, PhoneNumber, AlternativePhoneNumber, Email, Relationship, ManagedByAdminID, IsActive)
VALUES 
('Sarah', 'Johnson', '0839991122', '0839993344', 'sarah.j@gmail.com', 'Mother', @AdminDriverUserID, 1),
('Bongani', 'Khumalo', '0841112233', NULL, 'b.khumalo@gmail.com', 'Father', @AdminDriverUserID, 1);

DECLARE @Parent1ID INT = (SELECT ParentID FROM dbo.Parents WHERE Email = 'sarah.j@gmail.com');
DECLARE @Parent2ID INT = (SELECT ParentID FROM dbo.Parents WHERE Email = 'b.khumalo@gmail.com');

-- 6. Insert Addresses (Streamlined: Street, Suburb, City, Notes)
INSERT INTO dbo.Addresses (StreetAddress, Suburb, City, PickupNotes)
VALUES 
('12 Acacia Crescent', 'Claremont', 'Cape Town', 'Buzz Unit 4B at intercom'),
('14 Acacia Crescent', 'Claremont', 'Cape Town', 'Wait near front guardhouse'),
('88 Main Road', 'Mowbray', 'Cape Town', 'Red house, hoot once');

DECLARE @Address1ID INT = (SELECT AddressID FROM dbo.Addresses WHERE StreetAddress = '12 Acacia Crescent');
DECLARE @Address2ID INT = (SELECT AddressID FROM dbo.Addresses WHERE StreetAddress = '14 Acacia Crescent');
DECLARE @Address3ID INT = (SELECT AddressID FROM dbo.Addresses WHERE StreetAddress = '88 Main Road');

-- 7. Insert Students (Streamlined)
INSERT INTO dbo.Students (FirstName, LastName, DateOfBirth, Grade, EmergencyContactNumber, ParentID, SchoolID, AddressID, ManagedByAdminID, PickupTime, DropoffTime, IsActive)
VALUES 
('Liam', 'Johnson', '2014-03-15', 'Grade 5', '0839991122', @Parent1ID, @School1ID, @Address1ID, @AdminDriverUserID, '06:45', '14:45', 1),
('Emma', 'Johnson', '2017-08-22', 'Grade 2', '0839991122', @Parent1ID, @School1ID, @Address2ID, @AdminDriverUserID, '06:50', '14:45', 1),
('Sipho', 'Khumalo', '2011-11-05', 'Grade 8', '0841112233', @Parent2ID, @School2ID, @Address3ID, @AdminDriverUserID, '06:30', '15:15', 1);
GO

-- ============================================================================
-- 7. VERIFICATION QUERIES
-- ============================================================================
PRINT '---------------------------------------------------------';
PRINT 'Verification: Student Transport Roster';
PRINT '---------------------------------------------------------';
SELECT * FROM dbo.vw_StudentTransportRoster;

PRINT '---------------------------------------------------------';
PRINT 'Verification: Driver School Manifest';
PRINT '---------------------------------------------------------';
SELECT * FROM dbo.vw_DriverSchoolManifest;
GO
