namespace ClaimTrack.Data.Entities;

/// <summary>An insurer that claims are billed to.</summary>
public partial class Payer
{
    public int PayerId { get; set; }

    public string PayerCode { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string PayerType { get; set; } = null!;

    public string? Phone { get; set; }

    public short AppealWindowDays { get; set; }

    public bool IsActive { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Claim> Claims { get; set; } = new List<Claim>();

    public virtual ICollection<Patient> Patients { get; set; } = new List<Patient>();
}
