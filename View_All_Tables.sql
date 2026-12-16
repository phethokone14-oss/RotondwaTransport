-- ============================================================================
-- SCRIPT: View All Tables Individually (UPDATED)
-- Database: ScholarTransportDB
--
-- Instructions:
-- 1. To view ALL tables at once, simply press F5.
-- 2. To view just ONE table, highlight that line with your mouse and press F5.
-- ============================================================================

USE ScholarTransportDB;
GO

-- 1. View Users (Admins and Drivers)
SELECT * FROM dbo.Users;

-- 2. View Driver Profiles
SELECT * FROM dbo.Drivers;

-- 3. View Schools
SELECT * FROM dbo.Schools;

-- 4. View Driver to School Assignments
SELECT * FROM dbo.DriverSchools;

-- 5. View Parents
SELECT * FROM dbo.Parents;

-- 6. View Pickup Addresses
SELECT * FROM dbo.Addresses;

-- 7. View Students
SELECT * FROM dbo.Students;

-- 8. Complete Joined Transport Roster (Summary View)
SELECT * FROM dbo.vw_StudentTransportRoster;

-- 9. Driver Schools Manifest (Summary View)
SELECT * FROM dbo.vw_DriverSchoolManifest;
GO

