using InsuranceClaimManagement.DTOs;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.ViewModels
{
    public class CreateUserViewModel : CreateUserRequestDto
    {
        [Required(ErrorMessage =
            "Confirm the password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password),
            ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; }
            = string.Empty;
    }
}