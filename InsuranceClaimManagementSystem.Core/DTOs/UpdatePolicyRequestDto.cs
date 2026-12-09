using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class UpdatePolicyRequestDto
        : CreatePolicyRequestDto
    {
        [Required(ErrorMessage =
            "Select a policy status.")]
        [EnumDataType(typeof(PolicyStatus))]
        public PolicyStatus? Status { get; set; }

        [Required]
        [StringLength(12, MinimumLength = 12)]
        public string RowVersion { get; set; }
            = string.Empty;
    }
}