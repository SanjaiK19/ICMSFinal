using InsuranceClaimManagement.DTOs;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class AssignReviewerRequestDto
        : ClaimVersionRequestDto
    {
        [Required(ErrorMessage = "Select a reviewer.")]
        [StringLength(450)]
        public string ReviewerId { get; set; }
            = string.Empty;
    }
}