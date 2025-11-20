using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace BankFlow.Models
{
    public class UserManagementViewModel
    {
        public List<UserViewModel> ActiveUsers { get; set; } = new List<UserViewModel>();
        public List<PendingUserAction> PendingActions { get; set; } = new List<PendingUserAction>();
         
        public List<SelectListItem> Departments { get; set; } 
        public List<SelectListItem> Profiles { get; set; }



    }

    public class UserViewModel
    {
        public int Id { get; set; }
        public int UserCode { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string FullNames { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNo { get; set; } = string.Empty;
        public int UserStat { get; set; }
        public int ProfileCode { get; set; }
        public string ProfileName { get; set; } = string.Empty;
        public DateTime? LastLogin { get; set; }
        public DateTime CreateDate { get; set; }
    }
}