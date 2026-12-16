namespace ScholarTranp0rt.Models;

public enum UserRole
{
    Admin,
    Parent,
    Student
}

public class AppUser
{
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    
    // Role-specific linkages
    public int? LinkedParentId { get; set; }
    public int? LinkedStudentId { get; set; }
    public string? Grade { get; set; }
    public string? SchoolName { get; set; }
}

