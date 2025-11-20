using System;
using System.ComponentModel.DataAnnotations;

namespace BankFlow.Models
{
    public class PendingUserAction
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string ActionType { get; set; } = string.Empty;

        [Required]
        public string UserData { get; set; } = string.Empty;

        public string? CurrentData { get; set; } // Make nullable

        [Required]
        public int CreatedBy { get; set; }

        [Required]
        public DateTime CreatedDate { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = string.Empty;

        public int? ApprovedBy { get; set; } // Make nullable
        public DateTime? ApprovedDate { get; set; } // Make nullable
        public string? RejectionReason { get; set; } // Make nullable
    }
}