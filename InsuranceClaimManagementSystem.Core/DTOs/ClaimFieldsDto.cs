using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class ClaimFieldsDto : IValidatableObject
    {
        [Required(ErrorMessage = "Claim reference is required.")]
        [StringLength(50)]
        [Display(Name = "Claim Reference")]
        public string ClaimReference { get; set; }
            = string.Empty;

        [Required(ErrorMessage = "Incident date is required.")]
        [Display(Name = "Incident Date")]
        public DateOnly? IncidentDate { get; set; }

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(1000)]
        public string Description { get; set; }
            = string.Empty;

        [Display(Name = "Claim Amount")]
        public decimal ClaimAmount { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (ClaimAmount <= 0 ||
                ClaimAmount > 9999999999999999.99m)
            {
                yield return new ValidationResult(
                    "Claim amount must be positive and " +
                    "within the supported amount range.",
                    new[] { nameof(ClaimAmount) });
            }

            if (decimal.Round(ClaimAmount, 2) != ClaimAmount)
            {
                yield return new ValidationResult(
                    "Claim amount can have at most " +
                    "two decimal places.",
                    new[] { nameof(ClaimAmount) });
            }
        }
    }
}