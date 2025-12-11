using BankFlow.Models;

public class PendingMenuAction
{
    public int Id { get; set; }
    public int ProfileCode { get; set; }  // this links to Profiles.ProfileCode
    public int MenuId { get; set; }
    public string ActionType { get; set; }
    public int CreatedBy { get; set; }
    public User CreatedByUser { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; }

    public int? ApprovedBy { get; set; }
    public User ApprovedByUser { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }

    // Navigation properties
    public virtual Menu? Menu { get; set; }

    // Add this to map ProfileCode correctly
    public virtual Profile? Profile { get; set; }
}
