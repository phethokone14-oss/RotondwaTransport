using Microsoft.EntityFrameworkCore;
using ScholarTranp0rt.Data;
using ScholarTranp0rt.Models;

namespace ScholarTranp0rt.Services;

public class TransportDataService
{
    private readonly IDbContextFactory<ScholarDbContext>? _contextFactory;
    private readonly ILogger<TransportDataService>? _logger;

    private readonly List<SchoolModel> _schools = new();
    private readonly List<ParentModel> _parents = new();
    private readonly List<StudentModel> _students = new();

    public bool IsConnectedToDatabase { get; private set; } = false;

    public TransportDataService(IDbContextFactory<ScholarDbContext>? contextFactory = null, ILogger<TransportDataService>? logger = null)
    {
        _contextFactory = contextFactory;
        _logger = logger;
        InitializeData();
    }

    private void InitializeData()
    {
        bool loadedFromDb = false;

        if (_contextFactory != null)
        {
            try
            {
                using var context = _contextFactory.CreateDbContext();
                if (context.Database.CanConnect())
                {
                    _logger?.LogInformation("Successfully connected to ScholarTransportDB SQL Server.");
                    IsConnectedToDatabase = true;

                    // Ensure seed data exists in DB
                    EnsureDatabaseSeeded(context);

                    // Load schools from database
                    var dbSchools = context.Schools.AsNoTracking().ToList();
                    _schools.Clear();
                    foreach (var s in dbSchools)
                    {
                        _schools.Add(new SchoolModel
                        {
                            SchoolID = s.SchoolID,
                            SchoolName = s.SchoolName,
                            LogoUrl = ResolveSchoolLogo(s.SchoolName),
                            AssignedDriver = "Emmanuel Kone (Admin & Driver)",
                            TripType = "Morning & Afternoon",
                            StudentCount = 0
                        });
                    }

                    // Load parents from database
                    var dbParents = context.Parents
                        .Include(p => p.Students)
                        .AsNoTracking()
                        .ToList();

                    _parents.Clear();
                    foreach (var p in dbParents)
                    {
                        _parents.Add(new ParentModel
                        {
                            ParentId = p.ParentID,
                            FirstName = p.FirstName,
                            LastName = p.LastName,
                            PhoneNumber = p.PhoneNumber,
                            AlternativePhoneNumber = p.AlternativePhoneNumber,
                            Email = p.Email,
                            Relationship = p.Relationship,
                            ManagedByAdmin = "Emmanuel Kone",
                            StudentNames = p.Students.Select(s => $"{s.FirstName} {s.LastName}").ToList()
                        });
                    }

                    // Load students from database
                    var dbStudents = context.Students
                        .Include(s => s.Parent)
                        .Include(s => s.School)
                        .Include(s => s.Address)
                        .AsNoTracking()
                        .ToList();

                    _students.Clear();
                    foreach (var s in dbStudents)
                    {
                        var studentModel = new StudentModel
                        {
                            StudentId = s.StudentID,
                            FirstName = s.FirstName,
                            LastName = s.LastName,
                            Grade = s.Grade ?? "Grade 5",
                            EmergencyContactNumber = s.EmergencyContactNumber ?? s.Parent?.PhoneNumber ?? "",
                            PickupTime = s.PickupTime.HasValue ? s.PickupTime.Value.ToString(@"hh\:mm") : "06:45",
                            DropoffTime = s.DropoffTime.HasValue ? s.DropoffTime.Value.ToString(@"hh\:mm") : "14:30",
                            ParentId = s.ParentID,
                            ParentName = s.Parent != null ? $"{s.Parent.FirstName} {s.Parent.LastName}" : "",
                            ParentPhone = s.Parent?.PhoneNumber ?? "",
                            SchoolId = s.SchoolID,
                            SchoolName = s.School?.SchoolName ?? "",
                            SchoolLogoUrl = ResolveSchoolLogo(s.School?.SchoolName ?? ""),
                            AddressId = s.AddressID,
                            StreetAddress = s.Address?.StreetAddress ?? "",
                            Suburb = s.Address?.Suburb ?? "",
                            City = s.Address?.City ?? "Pretoria",
                            PickupNotes = s.Address?.PickupNotes ?? "",
                            DailyStatus = "Pending"
                        };
                        _students.Add(studentModel);
                    }

                    // Update student counts on schools
                    foreach (var sch in _schools)
                    {
                        sch.StudentCount = _students.Count(st => st.SchoolId == sch.SchoolID);
                    }

                    loadedFromDb = true;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Could not connect to SQL Server database. Falling back to in-memory store.");
                IsConnectedToDatabase = false;
            }
        }

        if (!loadedFromDb)
        {
            SeedFallbackMemoryData();
        }
    }

    private void EnsureDatabaseSeeded(ScholarDbContext context)
    {
        // 1. Ensure Admin User exists
        var adminUser = context.Users.FirstOrDefault(u => u.Email == "admin@rotondwatransport.co.za" || u.IsAdmin);
        if (adminUser == null)
        {
            adminUser = new UserEntity
            {
                FirstName = "Emmanuel",
                LastName = "Kone",
                Email = "admin@rotondwatransport.co.za",
                PhoneNumber = "0821234567",
                IsAdmin = true,
                IsDriver = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Users.Add(adminUser);
            context.SaveChanges();
        }

        // 2. Ensure Driver exists
        var driver = context.Drivers.FirstOrDefault(d => d.UserID == adminUser.UserID);
        if (driver == null)
        {
            driver = new DriverEntity
            {
                UserID = adminUser.UserID,
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Drivers.Add(driver);
            context.SaveChanges();
        }

        // 3. Ensure Partner Schools exist
        if (!context.Schools.Any())
        {
            var schoolsToAdd = new[]
            {
                new SchoolEntity { SchoolName = "Glenstantia Primary School", CreatedAt = DateTime.UtcNow },
                new SchoolEntity { SchoolName = "The Glen High School", CreatedAt = DateTime.UtcNow },
                new SchoolEntity { SchoolName = "Pro Arte Alphen Park", CreatedAt = DateTime.UtcNow }
            };
            context.Schools.AddRange(schoolsToAdd);
            context.SaveChanges();
        }

        // 4. Ensure Driver Schools links exist
        if (!context.DriverSchools.Any())
        {
            foreach (var sch in context.Schools.ToList())
            {
                context.DriverSchools.Add(new DriverSchoolEntity
                {
                    DriverID = driver.DriverID,
                    SchoolID = sch.SchoolID,
                    TripType = "Both",
                    AssignedDate = DateTime.UtcNow.Date,
                    IsActive = true
                });
            }
            context.SaveChanges();
        }

        // 5. Ensure initial Parents exist if none
        if (!context.Parents.Any())
        {
            var parent1 = new ParentEntity
            {
                FirstName = "Sarah",
                LastName = "Johnson",
                PhoneNumber = "0839991122",
                AlternativePhoneNumber = "0839993344",
                Email = "sarah.j@gmail.com",
                Relationship = "Mother",
                ManagedByAdminID = adminUser.UserID,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var parent2 = new ParentEntity
            {
                FirstName = "Bongani",
                LastName = "Khumalo",
                PhoneNumber = "0841112233",
                AlternativePhoneNumber = "0841115566",
                Email = "b.khumalo@gmail.com",
                Relationship = "Father",
                ManagedByAdminID = adminUser.UserID,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Parents.AddRange(parent1, parent2);
            context.SaveChanges();

            // Initial Addresses
            var addr1 = new AddressEntity { StreetAddress = "12 Acacia Crescent", Suburb = "Waterkloof Glen", City = "Pretoria", PickupNotes = "Buzz Unit 4B at intercom", CreatedAt = DateTime.UtcNow };
            var addr2 = new AddressEntity { StreetAddress = "14 Acacia Crescent", Suburb = "Waterkloof Glen", City = "Pretoria", PickupNotes = "Wait near front guardhouse", CreatedAt = DateTime.UtcNow };
            var addr3 = new AddressEntity { StreetAddress = "88 Main Road", Suburb = "Menlyn", City = "Pretoria", PickupNotes = "Red gate, hoot once", CreatedAt = DateTime.UtcNow };
            context.Addresses.AddRange(addr1, addr2, addr3);
            context.SaveChanges();

            var glenSchool = context.Schools.FirstOrDefault(s => s.SchoolName.Contains("Glenstantia")) ?? context.Schools.First();
            var theGlenSchool = context.Schools.FirstOrDefault(s => s.SchoolName.Contains("The Glen")) ?? context.Schools.First();

            var st1 = new StudentEntity
            {
                FirstName = "Liam",
                LastName = "Johnson",
                Grade = "Grade 5",
                EmergencyContactNumber = "0839991122",
                ParentID = parent1.ParentID,
                SchoolID = glenSchool.SchoolID,
                AddressID = addr1.AddressID,
                ManagedByAdminID = adminUser.UserID,
                PickupTime = new TimeSpan(6, 45, 0),
                DropoffTime = new TimeSpan(14, 30, 0),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var st2 = new StudentEntity
            {
                FirstName = "Emma",
                LastName = "Johnson",
                Grade = "Grade 2",
                EmergencyContactNumber = "0839991122",
                ParentID = parent1.ParentID,
                SchoolID = glenSchool.SchoolID,
                AddressID = addr2.AddressID,
                ManagedByAdminID = adminUser.UserID,
                PickupTime = new TimeSpan(6, 50, 0),
                DropoffTime = new TimeSpan(14, 30, 0),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var st3 = new StudentEntity
            {
                FirstName = "Sipho",
                LastName = "Khumalo",
                Grade = "Grade 8",
                EmergencyContactNumber = "0841112233",
                ParentID = parent2.ParentID,
                SchoolID = theGlenSchool.SchoolID,
                AddressID = addr3.AddressID,
                ManagedByAdminID = adminUser.UserID,
                PickupTime = new TimeSpan(6, 30, 0),
                DropoffTime = new TimeSpan(15, 0, 0),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Students.AddRange(st1, st2, st3);
            context.SaveChanges();
        }
    }

    private void SeedFallbackMemoryData()
    {
        _schools.Clear();
        _schools.AddRange(new[]
        {
            new SchoolModel 
            { 
                SchoolID = 1, 
                SchoolName = "Glenstantia Primary School", 
                LogoUrl = "Images/Glenstantia logo.jpg",
                AssignedDriver = "Emmanuel Kone (Admin & Driver)", 
                TripType = "Morning & Afternoon", 
                StudentCount = 2 
            },
            new SchoolModel 
            { 
                SchoolID = 2, 
                SchoolName = "The Glen High School", 
                LogoUrl = "Images/TheGlen logo.jpg",
                AssignedDriver = "Emmanuel Kone (Admin & Driver)", 
                TripType = "Morning & Afternoon", 
                StudentCount = 1 
            },
            new SchoolModel 
            { 
                SchoolID = 3, 
                SchoolName = "Pro Arte Alphen Park", 
                LogoUrl = "Images/ProArte logo.jpg",
                AssignedDriver = "Emmanuel Kone (Admin & Driver)", 
                TripType = "Morning Only", 
                StudentCount = 0 
            }
        });

        _parents.Clear();
        _parents.AddRange(new[]
        {
            new ParentModel
            {
                ParentId = 1,
                FirstName = "Sarah",
                LastName = "Johnson",
                PhoneNumber = "0839991122",
                AlternativePhoneNumber = "0839993344",
                Email = "sarah.j@gmail.com",
                Relationship = "Mother",
                ManagedByAdmin = "Emmanuel Kone",
                StudentNames = new List<string> { "Liam Johnson", "Emma Johnson" }
            },
            new ParentModel
            {
                ParentId = 2,
                FirstName = "Bongani",
                LastName = "Khumalo",
                PhoneNumber = "0841112233",
                AlternativePhoneNumber = "0841115566",
                Email = "b.khumalo@gmail.com",
                Relationship = "Father",
                ManagedByAdmin = "Emmanuel Kone",
                StudentNames = new List<string> { "Sipho Khumalo" }
            }
        });

        _students.Clear();
        _students.AddRange(new[]
        {
            new StudentModel
            {
                StudentId = 1,
                FirstName = "Liam",
                LastName = "Johnson",
                Grade = "Grade 5",
                EmergencyContactNumber = "0839991122",
                PickupTime = "06:45",
                DropoffTime = "14:30",
                ParentId = 1,
                ParentName = "Sarah Johnson",
                ParentPhone = "0839991122",
                SchoolId = 1,
                SchoolName = "Glenstantia Primary School",
                SchoolLogoUrl = "Images/Glenstantia logo.jpg",
                AddressId = 1,
                StreetAddress = "12 Acacia Crescent",
                Suburb = "Waterkloof Glen",
                City = "Pretoria",
                PickupNotes = "Buzz Unit 4B at intercom",
                DailyStatus = "PickedUp"
            },
            new StudentModel
            {
                StudentId = 2,
                FirstName = "Emma",
                LastName = "Johnson",
                Grade = "Grade 2",
                EmergencyContactNumber = "0839991122",
                PickupTime = "06:50",
                DropoffTime = "14:30",
                ParentId = 1,
                ParentName = "Sarah Johnson",
                ParentPhone = "0839991122",
                SchoolId = 1,
                SchoolName = "Glenstantia Primary School",
                SchoolLogoUrl = "Images/Glenstantia logo.jpg",
                AddressId = 2,
                StreetAddress = "14 Acacia Crescent",
                Suburb = "Waterkloof Glen",
                City = "Pretoria",
                PickupNotes = "Wait near front guardhouse",
                DailyStatus = "PickedUp"
            },
            new StudentModel
            {
                StudentId = 3,
                FirstName = "Sipho",
                LastName = "Khumalo",
                Grade = "Grade 8",
                EmergencyContactNumber = "0841112233",
                PickupTime = "06:30",
                DropoffTime = "15:00",
                ParentId = 2,
                ParentName = "Bongani Khumalo",
                ParentPhone = "0841112233",
                SchoolId = 2,
                SchoolName = "The Glen High School",
                SchoolLogoUrl = "Images/TheGlen logo.jpg",
                AddressId = 3,
                StreetAddress = "88 Main Road",
                Suburb = "Menlyn",
                City = "Pretoria",
                PickupNotes = "Red gate, hoot once outside",
                DailyStatus = "Pending"
            }
        });
    }

    public static string ResolveSchoolLogo(string schoolName)
    {
        if (string.IsNullOrWhiteSpace(schoolName))
            return "Images/Rotondwa logo.png";

        var normalized = schoolName.Replace(" ", "").Replace("-", "");
        if (normalized.Contains("Glenstantia", StringComparison.OrdinalIgnoreCase))
            return "Images/Glenstantia logo.jpg";
        if (normalized.Contains("TheGlen", StringComparison.OrdinalIgnoreCase) || normalized.Contains("GlenHigh", StringComparison.OrdinalIgnoreCase))
            return "Images/TheGlen logo.jpg";
        if (normalized.Contains("ProArte", StringComparison.OrdinalIgnoreCase) || normalized.Contains("Alphen", StringComparison.OrdinalIgnoreCase))
            return "Images/ProArte logo.jpg";
        return "Images/Rotondwa logo.png";
    }

    public List<StudentModel> GetStudents() => _students.ToList();
    public List<ParentModel> GetParents() => _parents.ToList();
    public List<SchoolModel> GetSchools() => _schools.ToList();

    public TransportStats GetStats() => new()
    {
        TotalStudents = _students.Count,
        TotalParents = _parents.Count,
        TotalSchools = _schools.Count,
        PickedUpCount = _students.Count(s => s.DailyStatus == "PickedUp" || s.DailyStatus == "DroppedOff"),
        PendingCount = _students.Count(s => s.DailyStatus == "Pending")
    };

    public void AddStudent(StudentModel student)
    {
        if (_contextFactory != null)
        {
            try
            {
                using var context = _contextFactory.CreateDbContext();
                if (context.Database.CanConnect())
                {
                    var admin = context.Users.FirstOrDefault(u => u.IsAdmin) ?? context.Users.FirstOrDefault();
                    int adminId = admin?.UserID ?? 1;

                    // 1. Insert Address
                    var addressEntity = new AddressEntity
                    {
                        StreetAddress = student.StreetAddress.Trim(),
                        Suburb = student.Suburb.Trim(),
                        City = student.City.Trim(),
                        PickupNotes = string.IsNullOrWhiteSpace(student.PickupNotes) ? null : student.PickupNotes.Trim(),
                        CreatedAt = DateTime.UtcNow
                    };
                    context.Addresses.Add(addressEntity);
                    context.SaveChanges();

                    // 2. Parse times
                    TimeSpan? pt = TimeSpan.TryParse(student.PickupTime, out var parsedPt) ? parsedPt : new TimeSpan(6, 45, 0);
                    TimeSpan? dt = TimeSpan.TryParse(student.DropoffTime, out var parsedDt) ? parsedDt : new TimeSpan(14, 30, 0);

                    // 3. Insert Student
                    var studentEntity = new StudentEntity
                    {
                        FirstName = student.FirstName.Trim(),
                        LastName = student.LastName.Trim(),
                        Grade = student.Grade.Trim(),
                        EmergencyContactNumber = student.EmergencyContactNumber.Trim(),
                        ParentID = student.ParentId,
                        SchoolID = student.SchoolId,
                        AddressID = addressEntity.AddressID,
                        ManagedByAdminID = adminId,
                        PickupTime = pt,
                        DropoffTime = dt,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    context.Students.Add(studentEntity);
                    context.SaveChanges();

                    student.StudentId = studentEntity.StudentID;
                    student.AddressId = addressEntity.AddressID;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to persist new student into database.");
            }
        }

        if (student.StudentId == 0)
        {
            student.StudentId = _students.Any() ? _students.Max(s => s.StudentId) + 1 : 1;
            student.AddressId = student.StudentId;
        }

        var parent = _parents.FirstOrDefault(p => p.ParentId == student.ParentId);
        if (parent != null)
        {
            student.ParentName = parent.FullName;
            student.ParentPhone = parent.PhoneNumber;
            if (!parent.StudentNames.Contains(student.FullName))
            {
                parent.StudentNames.Add(student.FullName);
            }
        }

        var school = _schools.FirstOrDefault(s => s.SchoolID == student.SchoolId);
        if (school != null)
        {
            student.SchoolName = school.SchoolName;
            student.SchoolLogoUrl = school.LogoUrl;
            school.StudentCount++;
        }

        _students.Add(student);
    }

    public void UpdateStudent(StudentModel updated)
    {
        if (_contextFactory != null)
        {
            try
            {
                using var context = _contextFactory.CreateDbContext();
                if (context.Database.CanConnect())
                {
                    var studentEntity = context.Students.Include(s => s.Address).FirstOrDefault(s => s.StudentID == updated.StudentId);
                    if (studentEntity != null)
                    {
                        studentEntity.FirstName = updated.FirstName.Trim();
                        studentEntity.LastName = updated.LastName.Trim();
                        studentEntity.Grade = updated.Grade.Trim();
                        studentEntity.EmergencyContactNumber = updated.EmergencyContactNumber.Trim();
                        studentEntity.ParentID = updated.ParentId;
                        studentEntity.SchoolID = updated.SchoolId;

                        if (TimeSpan.TryParse(updated.PickupTime, out var pt))
                            studentEntity.PickupTime = pt;
                        if (TimeSpan.TryParse(updated.DropoffTime, out var dt))
                            studentEntity.DropoffTime = dt;

                        if (studentEntity.Address != null)
                        {
                            studentEntity.Address.StreetAddress = updated.StreetAddress.Trim();
                            studentEntity.Address.Suburb = updated.Suburb.Trim();
                            studentEntity.Address.City = updated.City.Trim();
                            studentEntity.Address.PickupNotes = string.IsNullOrWhiteSpace(updated.PickupNotes) ? null : updated.PickupNotes.Trim();
                        }

                        context.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to update student {StudentId} in database.", updated.StudentId);
            }
        }

        var existing = _students.FirstOrDefault(s => s.StudentId == updated.StudentId);
        if (existing != null)
        {
            existing.FirstName = updated.FirstName;
            existing.LastName = updated.LastName;
            existing.Grade = updated.Grade;
            existing.EmergencyContactNumber = updated.EmergencyContactNumber;
            existing.PickupTime = updated.PickupTime;
            existing.DropoffTime = updated.DropoffTime;
            existing.StreetAddress = updated.StreetAddress;
            existing.Suburb = updated.Suburb;
            existing.City = updated.City;
            existing.PickupNotes = updated.PickupNotes;
            existing.ParentId = updated.ParentId;
            existing.SchoolId = updated.SchoolId;

            var parent = _parents.FirstOrDefault(p => p.ParentId == updated.ParentId);
            if (parent != null)
            {
                existing.ParentName = parent.FullName;
                existing.ParentPhone = parent.PhoneNumber;
            }

            var school = _schools.FirstOrDefault(s => s.SchoolID == updated.SchoolId);
            if (school != null)
            {
                existing.SchoolName = school.SchoolName;
                existing.SchoolLogoUrl = school.LogoUrl;
            }
        }
    }

    public void DeleteStudent(int studentId)
    {
        if (_contextFactory != null)
        {
            try
            {
                using var context = _contextFactory.CreateDbContext();
                if (context.Database.CanConnect())
                {
                    var studentEntity = context.Students.FirstOrDefault(s => s.StudentID == studentId);
                    if (studentEntity != null)
                    {
                        var addressId = studentEntity.AddressID;
                        context.Students.Remove(studentEntity);
                        context.SaveChanges();

                        var addressEntity = context.Addresses.FirstOrDefault(a => a.AddressID == addressId);
                        if (addressEntity != null)
                        {
                            context.Addresses.Remove(addressEntity);
                            context.SaveChanges();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to delete student {StudentId} from database.", studentId);
            }
        }

        var student = _students.FirstOrDefault(s => s.StudentId == studentId);
        if (student != null)
        {
            _students.Remove(student);
            var parent = _parents.FirstOrDefault(p => p.ParentId == student.ParentId);
            parent?.StudentNames.Remove(student.FullName);

            var school = _schools.FirstOrDefault(s => s.SchoolID == student.SchoolId);
            if (school != null && school.StudentCount > 0)
            {
                school.StudentCount--;
            }
        }
    }

    public void AddParent(ParentModel parent)
    {
        if (_contextFactory != null)
        {
            try
            {
                using var context = _contextFactory.CreateDbContext();
                if (context.Database.CanConnect())
                {
                    var admin = context.Users.FirstOrDefault(u => u.IsAdmin) ?? context.Users.FirstOrDefault();
                    int adminId = admin?.UserID ?? 1;

                    var parentEntity = new ParentEntity
                    {
                        FirstName = parent.FirstName.Trim(),
                        LastName = parent.LastName.Trim(),
                        PhoneNumber = parent.PhoneNumber.Trim(),
                        AlternativePhoneNumber = string.IsNullOrWhiteSpace(parent.AlternativePhoneNumber) ? null : parent.AlternativePhoneNumber.Trim(),
                        Email = parent.Email.Trim(),
                        Relationship = parent.Relationship,
                        ManagedByAdminID = adminId,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    context.Parents.Add(parentEntity);
                    context.SaveChanges();

                    parent.ParentId = parentEntity.ParentID;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to persist new parent into database.");
            }
        }

        if (parent.ParentId == 0)
        {
            parent.ParentId = _parents.Any() ? _parents.Max(p => p.ParentId) + 1 : 1;
        }

        _parents.Add(parent);
    }

    public void UpdateParent(ParentModel updated)
    {
        if (_contextFactory != null)
        {
            try
            {
                using var context = _contextFactory.CreateDbContext();
                if (context.Database.CanConnect())
                {
                    var parentEntity = context.Parents.FirstOrDefault(p => p.ParentID == updated.ParentId);
                    if (parentEntity != null)
                    {
                        parentEntity.FirstName = updated.FirstName.Trim();
                        parentEntity.LastName = updated.LastName.Trim();
                        parentEntity.PhoneNumber = updated.PhoneNumber.Trim();
                        parentEntity.AlternativePhoneNumber = string.IsNullOrWhiteSpace(updated.AlternativePhoneNumber) ? null : updated.AlternativePhoneNumber.Trim();
                        parentEntity.Email = updated.Email.Trim();
                        parentEntity.Relationship = updated.Relationship.Trim();
                        context.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to update parent {ParentId} in database.", updated.ParentId);
            }
        }

        var existing = _parents.FirstOrDefault(p => p.ParentId == updated.ParentId);
        if (existing != null)
        {
            existing.FirstName = updated.FirstName;
            existing.LastName = updated.LastName;
            existing.PhoneNumber = updated.PhoneNumber;
            existing.AlternativePhoneNumber = updated.AlternativePhoneNumber;
            existing.Email = updated.Email;
            existing.Relationship = updated.Relationship;

            // Also update any linked students' ParentName and ParentPhone
            foreach (var student in _students.Where(s => s.ParentId == updated.ParentId))
            {
                student.ParentName = existing.FullName;
                student.ParentPhone = existing.PhoneNumber;
            }
        }
    }

    public void DeleteParent(int parentId)
    {
        if (_contextFactory != null)
        {
            try
            {
                using var context = _contextFactory.CreateDbContext();
                if (context.Database.CanConnect())
                {
                    var parentEntity = context.Parents.Include(p => p.Students).FirstOrDefault(p => p.ParentID == parentId);
                    if (parentEntity != null)
                    {
                        context.Parents.Remove(parentEntity);
                        context.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to delete parent {ParentId} from database.", parentId);
            }
        }

        var parent = _parents.FirstOrDefault(p => p.ParentId == parentId);
        if (parent != null)
        {
            _parents.Remove(parent);
        }
    }

    public void AddSchool(SchoolModel school)
    {
        if (school.SchoolID == 0)
        {
            school.SchoolID = _schools.Any() ? _schools.Max(s => s.SchoolID) + 1 : 1;
        }
        _schools.Add(school);
    }

    public void UpdateDailyStatus(int studentId, string newStatus)
    {
        var student = _students.FirstOrDefault(s => s.StudentId == studentId);
        if (student != null)
        {
            student.DailyStatus = newStatus;
        }
    }
}
