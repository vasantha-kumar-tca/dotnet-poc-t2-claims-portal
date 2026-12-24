using ClaimTrack.Data.Entities;

using Microsoft.EntityFrameworkCore;

namespace ClaimTrack.Data;

/// <summary>EF Core access to the ClaimTrack database. The scripts in db/ own the schema, so there are no migrations.</summary>
public partial class ClaimTrackContext : DbContext
{
    public ClaimTrackContext(DbContextOptions<ClaimTrackContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Appeal> Appeals { get; set; }

    public virtual DbSet<Claim> Claims { get; set; }

    public virtual DbSet<Denial> Denials { get; set; }

    public virtual DbSet<Patient> Patients { get; set; }

    public virtual DbSet<Payer> Payers { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appeal>(entity =>
        {
            entity.HasIndex(e => e.DenialId, "IX_Appeals_DenialId");

            entity.HasIndex(e => e.DenialId, "UX_Appeals_DenialId_Pending")
                .IsUnique()
                .HasFilter("([Outcome]='Pending')");

            entity.Property(e => e.AppealNote).HasMaxLength(2000);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Outcome)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("Pending");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Appeals)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Appeals_Users_CreatedBy");

            entity.HasOne(d => d.Denial).WithMany(p => p.Appeals)
                .HasForeignKey(d => d.DenialId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Appeals_Denials");
        });

        modelBuilder.Entity<Claim>(entity =>
        {
            entity.HasIndex(e => new { e.AssignedToUserId, e.Status }, "IX_Claims_AssignedToUserId_Status");

            entity.HasIndex(e => new { e.PayerId, e.SubmittedDate }, "IX_Claims_Open").HasFilter("([Status] IN ('Submitted', 'Denied', 'Appealed'))");

            entity.HasIndex(e => e.PatientId, "IX_Claims_PatientId");

            entity.HasIndex(e => e.PayerId, "IX_Claims_PayerId");

            entity.HasIndex(e => e.ClaimNumber, "UX_Claims_ClaimNumber").IsUnique();

            entity.Property(e => e.BilledAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.ClaimNumber)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValueSql("('CLM-'+right('000000'+CONVERT([varchar](6),NEXT VALUE FOR [dbo].[ClaimNumberSequence]),(6)))");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.PaidAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.AssignedToUser).WithMany(p => p.Claims)
                .HasForeignKey(d => d.AssignedToUserId)
                .HasConstraintName("FK_Claims_Users_AssignedTo");

            entity.HasOne(d => d.Patient).WithMany(p => p.Claims)
                .HasForeignKey(d => d.PatientId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Claims_Patients");

            entity.HasOne(d => d.Payer).WithMany(p => p.Claims)
                .HasForeignKey(d => d.PayerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Claims_Payers");
        });

        modelBuilder.Entity<Denial>(entity =>
        {
            entity.HasIndex(e => e.ClaimId, "IX_Denials_ClaimId");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DenialNote).HasMaxLength(2000);
            entity.Property(e => e.DeniedAmount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.ReasonCode)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Claim).WithMany(p => p.Denials)
                .HasForeignKey(d => d.ClaimId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Denials_Claims");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Denials)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Denials_Users_CreatedBy");
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasIndex(e => e.PayerId, "IX_Patients_PayerId");

            entity.HasIndex(e => e.Mrn, "UX_Patients_Mrn").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.FirstName).HasMaxLength(50);
            entity.Property(e => e.Gender)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.LastName).HasMaxLength(50);
            entity.Property(e => e.MemberId)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.Mrn)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Payer).WithMany(p => p.Patients)
                .HasForeignKey(d => d.PayerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Patients_Payers");
        });

        modelBuilder.Entity<Payer>(entity =>
        {
            entity.HasIndex(e => e.Name, "UX_Payers_Name").IsUnique();

            entity.HasIndex(e => e.PayerCode, "UX_Payers_PayerCode").IsUnique();

            entity.Property(e => e.AppealWindowDays).HasDefaultValue((short)60);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.PayerCode)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.PayerType)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.UserName, "UX_Users_UserName").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DisplayName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.Role)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.UserName)
                .HasMaxLength(50)
                .IsUnicode(false);
        });
        modelBuilder.HasSequence<int>("ClaimNumberSequence")
            .StartsAt(501L)
            .HasMax(999999L);

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
