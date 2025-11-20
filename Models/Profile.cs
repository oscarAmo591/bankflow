using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BankFlow.Models
{
    public class Profile
    {
        public int Id { get; set; }

        [Required]
        public int ProfileCode { get; set; }

        [Required]
        [StringLength(20)]
        public string ProfileName { get; set; }

        [Required]
        [StringLength(50)]
        public string Descr { get; set; }

        [EmailAddress]
        [StringLength(50)]
        public string GroupMail { get; set; }

        public DateTime CreateDate { get; set; }

        public int ProfileStat { get; set; }

        public int? CreatedBy { get; set; }

        // Navigation properties
        public ICollection<ProfileMenu> ProfileMenus { get; set; }
        public ICollection<User> Users { get; set; }
    }
}