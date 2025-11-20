using System;
using System.ComponentModel.DataAnnotations;

namespace BankFlow.Models
{
    public class PendingDepartmentAction
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string ActionType { get; set; }

        [Required]
        public string DepartmentData { get; set; }

        public string CurrentData { get; set; }

        public int CreatedBy { get; set; }

        public DateTime CreatedDate { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; }

        public int? ApprovedBy { get; set; }

        public DateTime? ApprovedDate { get; set; }

        [StringLength(500)]
        public string RejectionReason { get; set; }
    }
}