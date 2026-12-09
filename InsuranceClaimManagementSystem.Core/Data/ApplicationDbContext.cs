using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InsuranceClaimManagement.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Business entity tables

        public DbSet<PolicyType> PolicyTypes { get; set; } = null!;

        public DbSet<Policy> Policies { get; set; } = null!;

        public DbSet<Claim> Claims { get; set; } = null!;

        public DbSet<ClaimDocument> ClaimDocuments { get; set; } = null!;

        public DbSet<ClaimReview> ClaimReviews { get; set; } = null!;

        public DbSet<ClaimSubmission> ClaimSubmissions { get; set; } = null!;

        public DbSet<ClaimStatusHistory> ClaimStatusHistories { get; set; } = null!;


        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            // Configure ASP.NET Core Identity tables

            base.OnModelCreating(modelBuilder);


            // =============================
            // ApplicationUser Configuration
            // =============================

            modelBuilder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.FullName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(u => u.IsActive)
                    .HasDefaultValue(true);

                entity.HasIndex(u => u.IsActive);
            });


            // =============================
            // PolicyType Configuration
            // =============================

            modelBuilder.Entity<PolicyType>(entity =>
            {
                entity.HasKey(pt => pt.PolicyTypeId);

                entity.HasIndex(pt => pt.Name)
                    .IsUnique();

                entity.Property(pt => pt.Name)
                    .IsRequired()
                    .HasMaxLength(100);
            });


            // =============================
            // Policy Configuration
            // =============================

            modelBuilder.Entity<Policy>(entity =>
            {
                entity.HasKey(p => p.PolicyId);

                entity.HasIndex(p => p.PolicyNumber)
                    .IsUnique();

                entity.HasIndex(p => new
                {
                    p.PolicyholderId,
                    p.Status
                });

                entity.Property(p => p.CoverageLimit)
                    .HasPrecision(18, 2);

                entity.Property(p => p.RemainingLimit)
                    .HasPrecision(18, 2);

                entity.Property(p => p.RowVersion)
                    .IsRowVersion();


                // PolicyType -> Policies

                entity.HasOne(p => p.PolicyType)
                    .WithMany(pt => pt.Policies)
                    .HasForeignKey(p => p.PolicyTypeId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Policyholder -> Policies

                entity.HasOne(p => p.Policyholder)
                    .WithMany(u => u.Policies)
                    .HasForeignKey(p => p.PolicyholderId)
                    .OnDelete(DeleteBehavior.Restrict);


                // SQL check constraints

                entity.ToTable("Policies", table =>
                {
                    table.HasCheckConstraint(
                        "CK_Policies_CoverageLimit",
                        "[CoverageLimit] > 0");

                    table.HasCheckConstraint(
                        "CK_Policies_RemainingLimit",
                        "[RemainingLimit] >= 0 AND " +
                        "[RemainingLimit] <= [CoverageLimit]");

                    table.HasCheckConstraint(
                        "CK_Policies_DateRange",
                        "[EndDate] >= [StartDate]");

                    table.HasCheckConstraint(
                        "CK_Policies_Status",
                        "[Status] IN (1, 2, 3)");
                });
            });


            // =============================
            // Claim Configuration
            // =============================

            modelBuilder.Entity<Claim>(entity =>
            {
                entity.HasKey(c => c.ClaimId);


                // Unique reference within each policy

                entity.HasIndex(c => new
                {
                    c.PolicyId,
                    c.ClaimReference
                })
                .IsUnique();


                // Indexes for reports and reviewer dashboard

                entity.HasIndex(c => new
                {
                    c.Status,
                    c.SubmittedAt
                });

                entity.HasIndex(c => new
                {
                    c.AssignedReviewerId,
                    c.Status
                });

                entity.Property(c => c.ClaimAmount)
                    .HasPrecision(18, 2);

                entity.Property(c => c.ApprovedAmount)
                    .HasPrecision(18, 2);

                entity.Property(c => c.RowVersion)
                    .IsRowVersion();


                // Policy -> Claims

                entity.HasOne(c => c.Policy)
                    .WithMany(p => p.Claims)
                    .HasForeignKey(c => c.PolicyId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Reviewer -> Assigned Claims

                entity.HasOne(c => c.AssignedReviewer)
                    .WithMany(u => u.AssignedClaims)
                    .HasForeignKey(c => c.AssignedReviewerId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Administrator -> Decided Claims

                entity.HasOne(c => c.DecidedBy)
                    .WithMany()
                    .HasForeignKey(c => c.DecidedById)
                    .OnDelete(DeleteBehavior.Restrict);


                // SQL check constraints

                entity.ToTable("Claims", table =>
                {
                    table.HasCheckConstraint(
                        "CK_Claims_ClaimAmount",
                        "[ClaimAmount] > 0");

                    table.HasCheckConstraint(
                        "CK_Claims_ApprovedAmount",
                        "[ApprovedAmount] IS NULL OR " +
                        "([ApprovedAmount] > 0 AND " +
                        "[ApprovedAmount] <= [ClaimAmount])");

                    table.HasCheckConstraint(
                        "CK_Claims_SubmissionVersion",
                        "[SubmissionVersion] >= 0");

                    table.HasCheckConstraint(
                        "CK_Claims_Status",
                        "[Status] BETWEEN 0 AND 8");
                });
            });


            // =============================
            // ClaimSubmission Configuration
            // =============================

            modelBuilder.Entity<ClaimSubmission>(entity =>
            {
                entity.HasKey(s => s.SubmissionId);

                entity.HasIndex(s => new
                {
                    s.ClaimId,
                    s.AttemptNumber
                })
                .IsUnique();

                entity.HasIndex(s => new
                {
                    s.Status,
                    s.CreatedAt
                });

                entity.Property(s => s.RowVersion)
                    .IsRowVersion();


                // Claim -> Submissions

                entity.HasOne(s => s.Claim)
                    .WithMany(c => c.Submissions)
                    .HasForeignKey(s => s.ClaimId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Composite alternate key used by documents

                entity.HasAlternateKey(s => new
                {
                    s.ClaimId,
                    s.SubmissionId
                });


                entity.ToTable("ClaimSubmissions", table =>
                {
                    table.HasCheckConstraint(
                        "CK_ClaimSubmissions_AttemptNumber",
                        "[AttemptNumber] > 0");

                    table.HasCheckConstraint(
                        "CK_ClaimSubmissions_Status",
                        "[Status] BETWEEN 0 AND 4");
                });
            });


            // =============================
            // ClaimDocument Configuration
            // =============================

            modelBuilder.Entity<ClaimDocument>(entity =>
            {
                entity.HasKey(d => d.ClaimDocumentId);


                // Claim -> Documents

                entity.HasOne(d => d.Claim)
                    .WithMany(c => c.Documents)
                    .HasForeignKey(d => d.ClaimId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Submission -> Documents
                // Ensures document and submission belong
                // to the same claim.

                entity.HasOne(d => d.Submission)
                    .WithMany(s => s.Documents)
                    .HasForeignKey(d => new
                    {
                        d.ClaimId,
                        d.SubmissionId
                    })
                    .HasPrincipalKey(s => new
                    {
                        s.ClaimId,
                        s.SubmissionId
                    })
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);


                entity.ToTable("ClaimDocuments", table =>
                {
                    table.HasCheckConstraint(
                        "CK_ClaimDocuments_FileSize",
                        "[FileSizeBytes] > 0");
                });
            });


            // =============================
            // ClaimReview Configuration
            // =============================

            modelBuilder.Entity<ClaimReview>(entity =>
            {
                entity.HasKey(r => r.ClaimReviewId);

                entity.HasIndex(r => new
                {
                    r.ClaimId,
                    r.ReviewedAt
                });


                // Claim -> Reviews

                entity.HasOne(r => r.Claim)
                    .WithMany(c => c.Reviews)
                    .HasForeignKey(r => r.ClaimId)
                    .OnDelete(DeleteBehavior.Restrict);


                // Reviewer -> Reviews

                entity.HasOne(r => r.Reviewer)
                    .WithMany()
                    .HasForeignKey(r => r.ReviewerId)
                    .OnDelete(DeleteBehavior.Restrict);


                entity.ToTable("ClaimReviews", table =>
                {
                    table.HasCheckConstraint(
                        "CK_ClaimReviews_Decision",
                        "[Decision] IN (1, 2, 3)");
                });
            });


            // =============================
            // ClaimStatusHistory Configuration
            // =============================

            modelBuilder.Entity<ClaimStatusHistory>(entity =>
            {
                entity.HasKey(h => h.ClaimStatusHistoryId);

                entity.HasIndex(h => new
                {
                    h.ClaimId,
                    h.ChangedAt
                });


                // Claim -> Status History

                entity.HasOne(h => h.Claim)
                    .WithMany(c => c.StatusHistories)
                    .HasForeignKey(h => h.ClaimId)
                    .OnDelete(DeleteBehavior.Restrict);


                // User -> Status Changes

                entity.HasOne(h => h.ChangedBy)
                    .WithMany()
                    .HasForeignKey(h => h.ChangedById)
                    .OnDelete(DeleteBehavior.Restrict);


                entity.ToTable("ClaimStatusHistories", table =>
                {
                    table.HasCheckConstraint(
                        "CK_ClaimStatusHistories_NewStatus",
                        "[NewStatus] BETWEEN 0 AND 8");

                    table.HasCheckConstraint(
                        "CK_ClaimStatusHistories_PreviousStatus",
                        "[PreviousStatus] IS NULL OR " +
                        "[PreviousStatus] BETWEEN 0 AND 8");
                });
            });
        }
    }
}