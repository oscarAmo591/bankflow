using System;
using System.ComponentModel.DataAnnotations;

namespace BankFlow.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        public int UserCode { get; set; }

        [Required]
        [StringLength(20)]
        public string UserName { get; set; }

        [Required]
        [StringLength(35)]
        public string FullNames { get; set; }

        [Required]
        [StringLength(20)]
        public string PhoneNo { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(50)]
        public string Email { get; set; }

        [Required]
        [StringLength(100)]
        public string Pwd { get; set; }

        [Required]
        [StringLength(100)]
        public string Salt { get; set; }

        public int UserStat { get; set; }

        [Required]
        public int ProfileCode { get; set; }

        public DateTime? LastLogin { get; set; }

        public DateTime CreateDate { get; set; }

        public bool ChangePwd { get; set; }

        public DateTime LastPwdChangeDate { get; set; }

        public int Attempts { get; set; }

        public int CreatedBy { get; set; }

        public int? DepartmentId { get; set; }

        public string? CurrentSessionId { get; set; }

        // RESTORE navigation properties but make them nullable
        public virtual Profile? Profile { get; set; }
        public virtual Department? Department { get; set; }
    }
}