using InsuranceClaimManagement.Models;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Models
{
    public class ClaimDocument
    {
        [Key]
        public int ClaimDocumentId { get; set; }

        // Foreign keys

        public int ClaimId { get; set; }

        public Guid? SubmissionId { get; set; }

        [Required]
        [MaxLength(255)]
        public string OriginalFileName { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(1024)]
        public string BlobName { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(100)]
        public string ContentType { get; set; }
            = string.Empty;

        public long FileSizeBytes { get; set; }

        public DateTimeOffset UploadedAt { get; set; }
            = DateTimeOffset.UtcNow;

        // Navigation properties

        public Claim Claim { get; set; } = null!;

        public ClaimSubmission? Submission { get; set; }
    }
}