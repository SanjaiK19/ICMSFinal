using InsuranceClaimManagement.Models;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTimeOffset CreatedAt { get; set; }
            = DateTimeOffset.UtcNow;

        // Navigation properties

        public ICollection<Policy> Policies { get; set; }
            = new List<Policy>();

        public ICollection<Claim> AssignedClaims { get; set; }
            = new List<Claim>();
    }
}