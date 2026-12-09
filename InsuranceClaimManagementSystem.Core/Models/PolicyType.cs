using InsuranceClaimManagement.Models;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Models
{
    public class PolicyType
    {
        [Key]
        public int PolicyTypeId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTimeOffset CreatedAt { get; set; }
            = DateTimeOffset.UtcNow;

        public DateTimeOffset? UpdatedAt { get; set; }

        // Navigation property

        public ICollection<Policy> Policies { get; set; }
            = new List<Policy>();
    }
}