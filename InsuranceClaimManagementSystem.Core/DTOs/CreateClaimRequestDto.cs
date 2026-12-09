using InsuranceClaimManagement.DTOs;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class CreateClaimRequestDto : ClaimFieldsDto
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Select a valid insurance policy.")]
        [Display(Name = "Insurance Policy")]
        public int PolicyId { get; set; }
    }
}