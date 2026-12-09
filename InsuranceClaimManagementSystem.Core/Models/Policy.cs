using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Models
{
    public class Policy
    {
        [Key]
        public int PolicyId { get; set; }

        [Required]
        [MaxLength(50)]
        public string PolicyNumber { get; set; }
            = string.Empty;

        // Foreign keys

        public int PolicyTypeId { get; set; }

        [Required]
        public string PolicyholderId { get; set; }
            = string.Empty;

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        [Precision(18, 2)]
        public decimal CoverageLimit { get; set; }

        [Precision(18, 2)]
        public decimal RemainingLimit { get; set; }

        public PolicyStatus Status { get; set; }
            = PolicyStatus.Active;

        public DateTimeOffset CreatedAt { get; set; }
            = DateTimeOffset.UtcNow;

        public DateTimeOffset? UpdatedAt { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();

        // Navigation properties

        public PolicyType PolicyType { get; set; }
            = null!;

        public ApplicationUser Policyholder { get; set; }
            = null!;

        public ICollection<Claim> Claims { get; set; }
            = new List<Claim>();
    }
}