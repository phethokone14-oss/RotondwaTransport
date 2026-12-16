namespace ScholarTranp0rt.Models;

public class StudentModel
{
    public int StudentId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public string Grade { get; set; } = string.Empty;
    public string EmergencyContactNumber { get; set; } = string.Empty;
    // Default times (used as fallback / displayed when no day-specific override)
    public string PickupTime { get; set; } = "06:45";
    public string DropoffTime { get; set; } = "14:45";

    // Per-day overrides (empty string = use the default above)
    public string MondayPickup { get; set; } = "";
    public string MondayDropoff { get; set; } = "";
    public string TuesdayPickup { get; set; } = "";
    public string TuesdayDropoff { get; set; } = "";
    public string WednesdayPickup { get; set; } = "";
    public string WednesdayDropoff { get; set; } = "";
    public string ThursdayPickup { get; set; } = "";
    public string ThursdayDropoff { get; set; } = "";
    public string FridayPickup { get; set; } = "";
    public string FridayDropoff { get; set; } = "";
    public bool IsActive { get; set; } = true;

    // Parent Link (1 Parent : Many Students)
    public int ParentId { get; set; }
    public string ParentName { get; set; } = string.Empty;
    public string ParentPhone { get; set; } = string.Empty;

    // School Link (1 School : Many Students)
    public int SchoolId { get; set; }
    public string SchoolName { get; set; } = string.Empty;
    public string SchoolLogoUrl { get; set; } = string.Empty;

    // Address Link (1 Student : 1 Address)
    public int AddressId { get; set; }
    public string StreetAddress { get; set; } = string.Empty;
    public string Suburb { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PickupNotes { get; set; } = string.Empty;

    // Daily Run Status (Pending, PickedUp, DroppedOff, Absent)
    public string DailyStatus { get; set; } = "Pending";
}

public class ParentModel
{
    public int ParentId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public string PhoneNumber { get; set; } = string.Empty;
    public string? AlternativePhoneNumber { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Relationship { get; set; } = "Parent";
    public string ManagedByAdmin { get; set; } = "Emmanuel Kone";
    public List<string> StudentNames { get; set; } = new();
}

public class SchoolModel
{
    public int SchoolID { get; set; }
    public string SchoolName { get; set; } = string.Empty;
    public string LogoUrl { get; set; } = string.Empty;
    public string AssignedDriver { get; set; } = "Emmanuel Kone (Admin)";
    public string TripType { get; set; } = "Both (Morning & Afternoon)";
    public int StudentCount { get; set; }
}

public class TransportStats
{
    public int TotalStudents { get; set; }
    public int TotalParents { get; set; }
    public int TotalSchools { get; set; }
    public int PickedUpCount { get; set; }
    public int PendingCount { get; set; }
}
