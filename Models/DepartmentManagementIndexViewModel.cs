using BankFlow.Models;
using System.Collections.Generic;

namespace BankFlow.ViewModels
{
    public class DepartmentManagementIndexViewModel
    {
        public List<Department> ActiveDepartments { get; set; } = new List<Department>();
        public List<PendingDepartmentAction> PendingActions { get; set; } = new List<PendingDepartmentAction>();
        public int NextDepartmentCode { get; set; }
    }
}