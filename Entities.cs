using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScholarTranp0rt.Data;

[Table("Users")]
public class UserEntity
{
    [Key]
    public int UserID { get; set; }

    [Required]
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? PasswordHash { get; set; }

    public bool IsAdmin { get; set; }
    public bool IsDriver { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("Drivers")]
public class DriverEntity
{
    [Key]
    public int DriverID { get; set; }

    public int UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public UserEntity? User { get; set; }

    public bool IsAvailable { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("Schools")]
public class SchoolEntity
{
    [Key]
    public int SchoolID { get; set; }

    [Required]
    [MaxLength(150)]
    public string SchoolName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<StudentEntity> Students { get; set; } = new();
    public List<DriverSchoolEntity> DriverSchools { get; set; } = new();
}

[Table("DriverSchools")]
public class DriverSchoolEntity
{
    [Key]
    public int DriverSchoolID { get; set; }

    public int DriverID { get; set; }

    [ForeignKey(nameof(DriverID))]
    public DriverEntity? Driver { get; set; }

    public int SchoolID { get; set; }

    [ForeignKey(nameof(SchoolID))]
    public SchoolEntity? School { get; set; }

    [MaxLength(20)]
    public string TripType { get; set; } = "Both";

    public DateTime AssignedDate { get; set; } = DateTime.UtcNow.Date;
    public bool IsActive { get; set; } = true;
}

[Table("Parents")]
public class ParentEntity
{
    [Key]
    public int ParentID { get; set; }

    [Required]
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? AlternativePhoneNumber { get; set; }

    [Required]
    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Relationship { get; set; } = "Parent";

    public int ManagedByAdminID { get; set; }

    [ForeignKey(nameof(ManagedByAdminID))]
    public UserEntity? ManagedByAdmin { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<StudentEntity> Students { get; set; } = new();
}

[Table("Addresses")]
public class AddressEntity
{
    [Key]
    public int AddressID { get; set; }

    [Required]
    [MaxLength(255)]
    public string StreetAddress { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Suburb { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? PickupNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("Students")]
public class StudentEntity
{
    [Key]
    public int StudentID { get; set; }

    [Required]
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    public DateTime? DateOfBirth { get; set; }

    [MaxLength(20)]
    public string? Grade { get; set; }

    [MaxLength(20)]
    public string? EmergencyContactNumber { get; set; }

    public int ParentID { get; set; }

    [ForeignKey(nameof(ParentID))]
    public ParentEntity? Parent { get; set; }

    public int SchoolID { get; set; }

    [ForeignKey(nameof(SchoolID))]
    public SchoolEntity? School { get; set; }

    public int AddressID { get; set; }

    [ForeignKey(nameof(AddressID))]
    public AddressEntity? Address { get; set; }

    public int ManagedByAdminID { get; set; }

    [ForeignKey(nameof(ManagedByAdminID))]
    public UserEntity? ManagedByAdmin { get; set; }

    public TimeSpan? PickupTime { get; set; }
    public TimeSpan? DropoffTime { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

