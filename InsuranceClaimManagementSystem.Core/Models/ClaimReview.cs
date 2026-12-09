using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Enums;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Models
{
    public class ClaimReview
    {
        [Key]
        public int ClaimReviewId { get; set; }

        // Foreign keys

        public int ClaimId { get; set; }

        [Required]
        public string ReviewerId { get; set; }
            = string.Empty;

        public ReviewDecision Decision { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Remarks { get; set; }
            = string.Empty;

        public DateTimeOffset ReviewedAt { get; set; }
            = DateTimeOffset.UtcNow;

        // Navigation properties

        public Claim Claim { get; set; } = null!;

        public ApplicationUser Reviewer { get; set; }
            = null!;
    }
}