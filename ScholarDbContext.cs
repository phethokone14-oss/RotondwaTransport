using Microsoft.EntityFrameworkCore;

namespace ScholarTranp0rt.Data;

public class ScholarDbContext : DbContext
{
    public ScholarDbContext(DbContextOptions<ScholarDbContext> options) : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<DriverEntity> Drivers => Set<DriverEntity>();
    public DbSet<SchoolEntity> Schools => Set<SchoolEntity>();
    public DbSet<DriverSchoolEntity> DriverSchools => Set<DriverSchoolEntity>();
    public DbSet<ParentEntity> Parents => Set<ParentEntity>();
    public DbSet<AddressEntity> Addresses => Set<AddressEntity>();
    public DbSet<StudentEntity> Students => Set<StudentEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Users
        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(e => e.UserID);
            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Drivers
        modelBuilder.Entity<DriverEntity>(entity =>
        {
            entity.ToTable("Drivers");
            entity.HasKey(e => e.DriverID);
            entity.HasOne(d => d.User)
                  .WithMany()
                  .HasForeignKey(d => d.UserID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Schools
        modelBuilder.Entity<SchoolEntity>(entity =>
        {
            entity.ToTable("Schools");
            entity.HasKey(e => e.SchoolID);
        });

        // DriverSchools
        modelBuilder.Entity<DriverSchoolEntity>(entity =>
        {
            entity.ToTable("DriverSchools");
            entity.HasKey(e => e.DriverSchoolID);
            entity.HasOne(ds => ds.Driver)
                  .WithMany()
                  .HasForeignKey(ds => ds.DriverID)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ds => ds.School)
                  .WithMany(s => s.DriverSchools)
                  .HasForeignKey(ds => ds.SchoolID)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Parents
        modelBuilder.Entity<ParentEntity>(entity =>
        {
            entity.ToTable("Parents");
            entity.HasKey(e => e.ParentID);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasOne(p => p.ManagedByAdmin)
                  .WithMany()
                  .HasForeignKey(p => p.ManagedByAdminID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Addresses
        modelBuilder.Entity<AddressEntity>(entity =>
        {
            entity.ToTable("Addresses");
            entity.HasKey(e => e.AddressID);
        });

        // Students
        modelBuilder.Entity<StudentEntity>(entity =>
        {
            entity.ToTable("Students");
            entity.HasKey(e => e.StudentID);
            entity.HasOne(s => s.Parent)
                  .WithMany(p => p.Students)
                  .HasForeignKey(s => s.ParentID)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.School)
                  .WithMany(sc => sc.Students)
                  .HasForeignKey(s => s.SchoolID)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.Address)
                  .WithMany()
                  .HasForeignKey(s => s.AddressID)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(s => s.ManagedByAdmin)
                  .WithMany()
                  .HasForeignKey(s => s.ManagedByAdminID)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

