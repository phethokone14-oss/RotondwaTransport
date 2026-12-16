# Scholar Transport Database (SSMS / Microsoft SQL Server)

This directory contains the database definition and initialization script for the **Scholar Transport** solution.

---

## 📌 Updated Entity-Relationship Diagram (ERD)

```mermaid
erDiagram
    USERS ||--o| DRIVERS : "is / extends"
    USERS ||--o{ PARENTS : "admin manages (1:N)"
    USERS ||--o{ STUDENTS : "admin manages (1:N)"
    PARENTS ||--|{ STUDENTS : "parent of (1:N)"
    SCHOOLS ||--o{ STUDENTS : "school attended (1:N)"
    ADDRESSES ||--|| STUDENTS : "pickup address (1:1)"
    DRIVERS ||--o{ DRIVERSCHOOLS : "drives to (M:N)"
    SCHOOLS ||--o{ DRIVERSCHOOLS : "serviced by"

    USERS {
        int UserID PK
        string FirstName
        string LastName
        string Email UK
        string PhoneNumber
        bit IsAdmin
        bit IsDriver
        bit IsActive
    }

    DRIVERS {
        int DriverID PK
        int UserID FK,UK
        bit IsAvailable
    }

    SCHOOLS {
        int SchoolID PK
        string SchoolName
    }

    DRIVERSCHOOLS {
        int DriverSchoolID PK
        int DriverID FK
        int SchoolID FK
        string TripType
        date AssignedDate
    }

    PARENTS {
        int ParentID PK
        string FirstName
        string LastName
        string PhoneNumber
        string Email UK
        int ManagedByAdminID FK
    }

    ADDRESSES {
        int AddressID PK
        string StreetAddress
        string Suburb
        string City
        string PickupNotes
    }

    STUDENTS {
        int StudentID PK
        string FirstName
        string LastName
        date DateOfBirth
        string Grade
        int ParentID FK
        int SchoolID FK
        int AddressID FK,UK
        int ManagedByAdminID FK
        time PickupTime
        time DropoffTime
    }
```

---

## 📋 Table Structure Summary

| Table | Included Columns | Notes |
| :--- | :--- | :--- |
| **`Users`** | `UserID`, `FirstName`, `LastName`, `Email`, `PhoneNumber`, `IsAdmin`, `IsDriver`, `IsActive` | Admin is also the driver for now |
| **`Drivers`** | `DriverID`, `UserID`, `IsAvailable` | References `Users` |
| **`Schools`** | `SchoolID`, `SchoolName` | Streamlined as requested |
| **`DriverSchools`** | `DriverSchoolID`, `DriverID`, `SchoolID`, `TripType`, `AssignedDate` | Driver drives to many schools |
| **`Parents`** | `ParentID`, `FirstName`, `LastName`, `PhoneNumber`, `Email`, `Relationship`, `ManagedByAdminID` | Admin manages parents |
| **`Addresses`** | `AddressID`, `StreetAddress`, `Suburb`, `City`, `PickupNotes` | Removed postal code, lat/long |
| **`Students`** | `StudentID`, `FirstName`, `LastName`, `DateOfBirth`, `Grade`, `EmergencyContactNumber`, `ParentID`, `SchoolID`, `AddressID`, `ManagedByAdminID`, `PickupTime`, `DropoffTime` | Removed medical notes; 1 address per student |

---

## 🚀 How to Run in SSMS

1. Open **SSMS** and connect to `TRAUYARES\SQLEXPRESS`.
2. Open `Database\ScholarTransport_Database.sql`.
3. Press **F5** to execute.
