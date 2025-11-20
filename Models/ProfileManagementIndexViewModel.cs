using BankFlow.Models;
using System.Collections.Generic;

namespace BankFlow.ViewModels
{
    public class ProfileManagementIndexViewModel
    {
        public List<Profile> ActiveProfiles { get; set; } = new List<Profile>();
        public List<PendingProfileAction> PendingActions { get; set; } = new List<PendingProfileAction>();
        public int NextProfileCode { get; set; } = 1;
    }
}