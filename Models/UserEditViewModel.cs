// File: UserEditViewModel.cs
using BankFlow.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace BankFlow.ViewModels
{
    public class UserEditViewModel
    {
        // User fields that can be edited
        public int Id { get; set; }
        public string UserCode { get; set; } // Display only
        public string UserName { get; set; }
        public string FullNames { get; set; }
        public string PhoneNo { get; set; }
        public string Email { get; set; }
        public int ProfileCode { get; set; } // Selected profile
        public int? DepartmentId { get; set; } // Selected department
        public int UserStat { get; set; } // User status (Active, Locked, etc.)

        // Dropdown data for the Edit Modal
        public IEnumerable<SelectListItem> Profiles { get; set; }
        public IEnumerable<SelectListItem> Departments { get; set; }
    }
}