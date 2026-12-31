namespace ClaimTrack.Data.Entities;

/// <summary>A payer's refusal to pay a claim.</summary>
public partial class Denial
{
    public int DenialId { get; set; }

    public int ClaimId { get; set; }

    public string ReasonCode { get; set; } = null!;

    public DateOnly DeniedDate { get; set; }

    public decimal DeniedAmount { get; set; }

    public string? DenialNote { get; set; }

    public DateOnly AppealDeadline { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Appeal> Appeals { get; set; } = new List<Appeal>();

    public virtual Claim Claim { get; set; } = null!;

    public virtual User CreatedByUser { get; set; } = null!;
}
