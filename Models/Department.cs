using System;
using System.ComponentModel.DataAnnotations;

namespace BankFlow.Models
{
    public class Department
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string DepartmentCode { get; set; }

        [Required]
        [StringLength(100)]
        public string DepartmentName { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        [StringLength(20)]
        public string BranchCode { get; set; }

        [StringLength(100)]
        public string BranchName { get; set; }

        [StringLength(200)]
        public string Location { get; set; }

        [StringLength(20)]
        public string Phone { get; set; }

        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; }

        public int? ManagerId { get; set; }

        public int Status { get; set; }

        public int CreatedBy { get; set; }

        public DateTime CreateDate { get; set; }

        public int? UpdatedBy { get; set; }

        public DateTime? UpdateDate { get; set; }

        // Navigation properties
        public ICollection<User> Users { get; set; }
    }
}