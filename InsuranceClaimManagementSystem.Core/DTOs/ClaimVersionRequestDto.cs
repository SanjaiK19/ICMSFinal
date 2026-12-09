using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class ClaimVersionRequestDto
    {
        [Required]
        [StringLength(12, MinimumLength = 12)]
        public string RowVersion { get; set; }
            = string.Empty;
    }
}