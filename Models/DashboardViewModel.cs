using System.Collections.Generic;
using BankFlow.Models;

namespace BankFlow.Models
{
    public class DashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int LockedUsers { get; set; }
        public int TotalProfiles { get; set; }
        public int PendingActions { get; set; }
        public List<User> Users { get; set; }
        public List<Profile> Profiles { get; set; }
        public List<UserActivity> RecentActivities { get; set; }
        public UserSummary CurrentUser { get; set; }
    }

    public class UserSummary
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string ProfileName { get; set; }
        public string DepartmentName { get; set; }
        public DateTime? LastLogin { get; set; }
        public int UserStat { get; set; }
    }

    public class UserActivity
    {
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string ActivityType { get; set; }
        public DateTime Timestamp { get; set; }
        public string Description { get; set; }
    }
}