using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Enums;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Models
{
    public class ClaimSubmission
    {
        [Key]
        public Guid SubmissionId { get; set; }
            = Guid.NewGuid();

        // Foreign key

        public int ClaimId { get; set; }

        public int AttemptNumber { get; set; }

        [Required]
        [MaxLength(1024)]
        public string RequestBlobName { get; set; }
            = string.Empty;

        public SubmissionStatus Status { get; set; }
            = SubmissionStatus.Pending;

        [MaxLength(1000)]
        public string? ResultMessage { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
            = DateTimeOffset.UtcNow;

        public DateTimeOffset? ProcessedAt { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();

        // Navigation properties

        public Claim Claim { get; set; } = null!;

        public ICollection<ClaimDocument> Documents { get; set; }
            = new List<ClaimDocument>();
    }
}