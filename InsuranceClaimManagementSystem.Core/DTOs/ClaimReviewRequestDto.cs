using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class ClaimReviewRequestDto
        : ClaimVersionRequestDto
    {
        [Required(ErrorMessage = "Select a review action.")]
        [EnumDataType(typeof(ReviewerAction))]
        public ReviewerAction? Action { get; set; }

        [Required(ErrorMessage = "Enter review remarks.")]
        [StringLength(300)]
        public string Remarks { get; set; }
            = string.Empty;

        public bool DocumentsVerified { get; set; }
    }
}