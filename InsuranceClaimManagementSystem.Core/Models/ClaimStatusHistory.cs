using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Enums;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Models
{
    public class ClaimStatusHistory
    {
        [Key]
        public int ClaimStatusHistoryId { get; set; }

        // Foreign key

        public int ClaimId { get; set; }

        public ClaimStatus? PreviousStatus { get; set; }

        public ClaimStatus NewStatus { get; set; }

        public string? ChangedById { get; set; }

        [MaxLength(1000)]
        public string? Remarks { get; set; }

        public DateTimeOffset ChangedAt { get; set; }
            = DateTimeOffset.UtcNow;

        // Navigation properties

        public Claim Claim { get; set; } = null!;

        public ApplicationUser? ChangedBy { get; set; }
    }
}