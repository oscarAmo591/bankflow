public class PendingMenuFilter
{
    public int? ProfileCode { get; set; }      // filter by profile
    public int? MenuId { get; set; }           // filter by menu
    public DateTime? RequestedFrom { get; set; } // filter by start date
    public DateTime? RequestedTo { get; set; }   // filter by end date
    public string ActionType { get; set; }     // "assign" or "remove"
}

