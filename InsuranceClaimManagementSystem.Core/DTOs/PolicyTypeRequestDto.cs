using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class PolicyTypeRequestDto
    {
        [Required(ErrorMessage =
            "Policy type name is required.")]
        [StringLength(100, ErrorMessage =
            "Name cannot exceed 100 characters.")]
        public string Name { get; set; }
            = string.Empty;

        [StringLength(500, ErrorMessage =
            "Description cannot exceed 500 characters.")]
        public string? Description { get; set; }

        [Required(ErrorMessage =
            "Active status is required.")]
        public bool? IsActive { get; set; }
    }
}