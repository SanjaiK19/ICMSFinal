using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class UserStatusRequestDto
    {
        [Required(ErrorMessage = "Account status is required.")]
        public bool? IsActive { get; set; }
    }
}