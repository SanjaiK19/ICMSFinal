using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Models
{
    public class Claim
    {
        [Key]
        public int ClaimId { get; set; }

        [Required]
        [MaxLength(50)]
        public string ClaimReference { get; set; }
            = string.Empty;

        // Foreign key

        public int PolicyId { get; set; }

        public DateOnly IncidentDate { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Description { get; set; }
            = string.Empty;

        [Precision(18, 2)]
        public decimal ClaimAmount { get; set; }

        [Precision(18, 2)]
        public decimal? ApprovedAmount { get; set; }

        public ClaimStatus Status { get; set; }
            = ClaimStatus.Draft;

        // Reviewer assignment

        public string? AssignedReviewerId { get; set; }

        public DateTimeOffset? AssignedAt { get; set; }

        // Final decision

        public string? DecidedById { get; set; }

        [MaxLength(1000)]
        public string? DecisionReason { get; set; }

        public DateTimeOffset? DecidedAt { get; set; }

        // Submission tracking

        public int SubmissionVersion { get; set; }

        public DateTimeOffset? SubmittedAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
            = DateTimeOffset.UtcNow;

        public DateTimeOffset? UpdatedAt { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();

        // Navigation properties

        public Policy Policy { get; set; } = null!;

        public ApplicationUser? AssignedReviewer { get; set; }

        public ApplicationUser? DecidedBy { get; set; }

        public ICollection<ClaimDocument> Documents { get; set; }
            = new List<ClaimDocument>();

        public ICollection<ClaimReview> Reviews { get; set; }
            = new List<ClaimReview>();

        public ICollection<ClaimSubmission> Submissions { get; set; }
            = new List<ClaimSubmission>();

        public ICollection<ClaimStatusHistory> StatusHistories
        { get; set; } = new List<ClaimStatusHistory>();
    }
}