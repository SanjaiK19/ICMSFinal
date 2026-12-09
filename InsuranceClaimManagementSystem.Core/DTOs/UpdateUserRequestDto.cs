using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class UpdateUserRequestDto
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;
    }
}