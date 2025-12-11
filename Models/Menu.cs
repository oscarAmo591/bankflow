using System.Collections.Generic;

namespace BankFlow.Models
{
    public class Menu
    {
        public int Id { get; set; }
        public string MenuName { get; set; }
        public string Url { get; set; }
        public int? ParentId { get; set; }
        public int Order { get; set; }

        // Navigation properties
        public virtual Menu Parent { get; set; }
        public virtual ICollection<Menu> Children { get; set; }
        public virtual ICollection<ProfileMenu> ProfileMenu { get; set; }
    }
}
