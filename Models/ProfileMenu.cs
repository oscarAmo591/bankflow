using System.ComponentModel.DataAnnotations;

namespace BankFlow.Models
{
    public class ProfileMenu
    {
        [Required]
        public int ProfileCode { get; set; }

        [Required]
        public int MenuId { get; set; }

        // Navigation properties
        public Profile Profile { get; set; }
        public Menu Menu { get; set; }
    }
}