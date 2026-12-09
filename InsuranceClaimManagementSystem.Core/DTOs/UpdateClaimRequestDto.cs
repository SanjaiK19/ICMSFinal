using InsuranceClaimManagement.DTOs;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class UpdateClaimRequestDto : ClaimFieldsDto
    {
        [Required]
        [StringLength(12, MinimumLength = 12)]
        public string RowVersion { get; set; }
            = string.Empty;
    }
}