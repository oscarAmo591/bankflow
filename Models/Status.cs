using System.ComponentModel.DataAnnotations;

namespace BankFlow.Models
{
    public class Status
    {
        [Required]
        public int STATUSID { get; set; }

        [Required]
        public string STATUSDESC { get; set; }
    }
}