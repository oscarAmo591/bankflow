using Microsoft.EntityFrameworkCore;
using BankFlow.Models;

namespace BankFlow.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Profile> Profiles { get; set; }
        public DbSet<Menu> Menu { get; set; }
        public DbSet<ProfileMenu> ProfileMenu { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<PendingUserAction> PendingUserActions { get; set; }
        public DbSet<PendingProfileAction> PendingProfileActions { get; set; }
        public DbSet<PendingDepartmentAction> PendingDepartmentActions { get; set; }


        public DbSet<Status> Status { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configure composite key for ProfileMenu
            modelBuilder.Entity<ProfileMenu>()
                .HasKey(pm => new { pm.ProfileCode, pm.MenuId });

            // Configure unique constraints
            modelBuilder.Entity<User>()
                .HasIndex(u => u.UserCode)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.UserName)
                .IsUnique();

            modelBuilder.Entity<Profile>()
                .HasIndex(p => p.ProfileName)
                .IsUnique();

            modelBuilder.Entity<Department>()
                .HasIndex(d => d.DepartmentCode)
                .IsUnique();

            // Configure relationships - FIXED: Use ProfileCode instead of ProfileId
            modelBuilder.Entity<User>()
                .HasOne(u => u.Profile)
                .WithMany(p => p.Users)
                .HasForeignKey(u => u.ProfileCode) // This should match your database column
                .HasPrincipalKey(p => p.Id) // Profile's primary key is Id
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Department)
                .WithMany(d => d.Users)
                .HasForeignKey(u => u.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProfileMenu>()
                .HasOne(pm => pm.Profile)
                .WithMany(p => p.ProfileMenus)
                .HasForeignKey(pm => pm.ProfileCode)
                .HasPrincipalKey(p => p.Id) // Profile's primary key is Id
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProfileMenu>()
                .HasOne(pm => pm.Menu)
                .WithMany(m => m.ProfileMenu)
                .HasForeignKey(pm => pm.MenuId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Menu>()
                .HasOne(m => m.Parent)
                .WithMany(m => m.Children)
                .HasForeignKey(m => m.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}