using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class CreatePolicyRequestDto : IValidatableObject
    {
        [Required(ErrorMessage =
            "Policy number is required.")]
        [StringLength(50)]
        public string PolicyNumber { get; set; }
            = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage =
            "Select a valid policy type.")]
        public int PolicyTypeId { get; set; }

        [Required(ErrorMessage =
            "Select a policyholder.")]
        [StringLength(450)]
        public string PolicyholderId { get; set; }
            = string.Empty;

        [Required(ErrorMessage =
            "Start date is required.")]
        public DateOnly? StartDate { get; set; }

        [Required(ErrorMessage =
            "End date is required.")]
        public DateOnly? EndDate { get; set; }

        public decimal CoverageLimit { get; set; }


        // Cross-field business validation

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (StartDate.HasValue &&
                EndDate.HasValue &&
                EndDate.Value < StartDate.Value)
            {
                yield return new ValidationResult(
                    "End date cannot be before start date.",
                    new[] { nameof(EndDate) });
            }

            if (CoverageLimit <= 0 ||
                CoverageLimit > 9999999999999999.99m)
            {
                yield return new ValidationResult(
                    "Coverage limit must be positive and " +
                    "within the supported amount range.",
                    new[] { nameof(CoverageLimit) });
            }

            if (decimal.Round(CoverageLimit, 2)
                != CoverageLimit)
            {
                yield return new ValidationResult(
                    "Coverage limit cannot contain more " +
                    "than two decimal places.",
                    new[] { nameof(CoverageLimit) });
            }
        }
    }
}