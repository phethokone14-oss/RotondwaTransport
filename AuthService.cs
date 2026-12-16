using ScholarTranp0rt.Models;

namespace ScholarTranp0rt.Services;

public class AuthService
{
    public const string MasterPassword = "Scholar123!";

    private readonly List<AppUser> _users = new()
    {
        new AppUser
        {
            Email = "admin@rotondwatransport.co.za",
            FullName = "Emmanuel Kone",
            Role = UserRole.Admin,
            PhoneNumber = "+27 82 123 4567"
        },
        new AppUser
        {
            Email = "admin.david@scholartransport.co.za",
            FullName = "Emmanuel Kone",
            Role = UserRole.Admin,
            PhoneNumber = "+27 82 123 4567"
        },
        new AppUser
        {
            Email = "sarah.j@gmail.com",
            FullName = "Sarah Johnson",
            Role = UserRole.Parent,
            PhoneNumber = "083 999 1122",
            LinkedParentId = 1
        },
        new AppUser
        {
            Email = "b.khumalo@gmail.com",
            FullName = "Bongani Khumalo",
            Role = UserRole.Parent,
            PhoneNumber = "084 111 2233",
            LinkedParentId = 2
        },
        new AppUser
        {
            Email = "sipho.khumalo@school.co.za",
            FullName = "Sipho Khumalo",
            Role = UserRole.Student,
            PhoneNumber = "084 111 2233",
            LinkedStudentId = 3,
            Grade = "Grade 8",
            SchoolName = "The Glen High School"
        }
    };

    public AppUser? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser != null;

    public event Action? OnChange;

    public bool Login(string email, string password, out string errorMessage)
    {
        errorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            errorMessage = "Please enter both email and password.";
            return false;
        }

        // Check master password
        if (password != MasterPassword && password != "admin" && password != "password")
        {
            errorMessage = $"Invalid password. All profiles use the company password: {MasterPassword}";
            return false;
        }

        var user = _users.FirstOrDefault(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user == null)
        {
            errorMessage = "No profile found with this email. New users must be added by Admin Emmanuel Kone.";
            return false;
        }

        CurrentUser = user;
        NotifyStateChanged();
        return true;
    }

    public void QuickLogin(UserRole role)
    {
        CurrentUser = _users.FirstOrDefault(u => u.Role == role);
        NotifyStateChanged();
    }

    public void Logout()
    {
        CurrentUser = null;
        NotifyStateChanged();
    }

    public void RegisterUserByAdmin(AppUser newUser)
    {
        _users.Add(newUser);
    }

    private void NotifyStateChanged() => OnChange?.Invoke();
}
