namespace ClaimTrack.Data.Entities;

/// <summary>A challenge to a denial. A denial can be appealed again after a lost appeal.</summary>
public partial class Appeal
{
    public int AppealId { get; set; }

    public int DenialId { get; set; }

    public DateOnly AppealDate { get; set; }

    public string AppealNote { get; set; } = null!;

    public string Outcome { get; set; } = null!;

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual Denial Denial { get; set; } = null!;
}
