using InsuranceClaimManagement.DTOs;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class ClaimDecisionRequestDto
        : ClaimVersionRequestDto, IValidatableObject
    {
        [Required(ErrorMessage = "Select a final decision.")]
        public bool? Approve { get; set; }

        public decimal? ApprovedAmount { get; set; }

        [Required(ErrorMessage = "A decision reason is required.")]
        [StringLength(300)]
        public string Reason { get; set; }
            = string.Empty;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (Approve == true)
            {
                if (!ApprovedAmount.HasValue ||
                    ApprovedAmount.Value <= 0 ||
                    ApprovedAmount.Value >
                        9999999999999999.99m)
                {
                    yield return new ValidationResult(
                        "Enter a valid positive approved amount.",
                        new[] { nameof(ApprovedAmount) });
                }
                else if (
                    decimal.Round(ApprovedAmount.Value, 2)
                    != ApprovedAmount.Value)
                {
                    yield return new ValidationResult(
                        "Approved amount can have at most " +
                        "two decimal places.",
                        new[] { nameof(ApprovedAmount) });
                }
            }

            if (Approve == false &&
                ApprovedAmount.HasValue &&
                ApprovedAmount.Value != 0)
            {
                yield return new ValidationResult(
                    "A rejected claim cannot have an approved amount.",
                    new[] { nameof(ApprovedAmount) });
            }
        }
    }
}