using BankFlow.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace BankFlow.ViewModels
{
    // Define this class in BankFlow.ViewModels
    public class UserManagementIndexViewModel
    {
        // Data for the 'Active Users' tab
        public List<User> ActiveUsers { get; set; } = new List<User>();

        // Data for the 'Pending Actions' tab
        public List<PendingUserAction> PendingActions { get; set; } = new List<PendingUserAction>();

        // *** FIX 1: Property definition for the Razor page ***
        public string NextUserCode { get; set; }

        // Reference data for the 'New User' modal
        public IEnumerable<SelectListItem> Profiles { get; set; }
        public IEnumerable<SelectListItem> Departments { get; set; }

        public List<Profile> ActiveProfiles { get; set; }
        //public List<PendingProfileAction> PendingActions { get; set; }
        public int NextProfileCode { get; set; }
    }
}