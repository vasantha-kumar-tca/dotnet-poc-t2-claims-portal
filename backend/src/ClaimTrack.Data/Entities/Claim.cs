namespace ClaimTrack.Data.Entities;

/// <summary>A medical claim sent to a payer for one patient.</summary>
public partial class Claim
{
    public int ClaimId { get; set; }

    public string ClaimNumber { get; set; } = null!;

    public int PatientId { get; set; }

    public int PayerId { get; set; }

    public int? AssignedToUserId { get; set; }

    public DateOnly ServiceDate { get; set; }

    public DateOnly SubmittedDate { get; set; }

    public decimal BilledAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public string Status { get; set; } = null!;

    public byte[] RowVersion { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User? AssignedToUser { get; set; }

    public virtual ICollection<Denial> Denials { get; set; } = new List<Denial>();

    public virtual Patient Patient { get; set; } = null!;

    public virtual Payer Payer { get; set; } = null!;
}
