using BankFlow.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.AccessControl;

namespace BankFlow.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Profile> Profiles { get; set; }
        public DbSet<Menu> Menu { get; set; }
        public DbSet<ProfileMenu> ProfileMenu { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<PendingUserAction> PendingUserActions { get; set; }
        public DbSet<PendingProfileAction> PendingProfileActions { get; set; }
        public DbSet<PendingDepartmentAction> PendingDepartmentActions { get; set; }
        public DbSet<PendingMenuAction> PendingMenuActions { get; set; }
        public DbSet<Status> Status { get; set; }

        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Module> Modules { get; set; }

        public DbSet<AuditViewModel> AuditView { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AuditViewModel>().HasNoKey().ToView("AuditView");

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

            // AuditLog relationships

            modelBuilder.Entity<AuditLog>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AuditLog>()
                .HasOne(a => a.Module)
                .WithMany()
                .HasForeignKey(a => a.ModuleId)
                .OnDelete(DeleteBehavior.Restrict);


            // PendingMenuAction relationships
            modelBuilder.Entity<PendingMenuAction>()
                .HasOne(p => p.Profile)
                .WithMany()
                .HasForeignKey(p => p.ProfileCode)
                .HasPrincipalKey(p => p.ProfileCode)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PendingMenuAction>()
                .HasOne(p => p.Menu)
                .WithMany()
                .HasForeignKey(p => p.MenuId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PendingMenuAction>()
                .HasOne(p => p.CreatedByUser)
                .WithMany()
                .HasForeignKey(p => p.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PendingMenuAction>()
                .HasOne(p => p.ApprovedByUser)
                .WithMany()
                .HasForeignKey(p => p.ApprovedBy)
                .OnDelete(DeleteBehavior.Restrict);

        }
    }
}