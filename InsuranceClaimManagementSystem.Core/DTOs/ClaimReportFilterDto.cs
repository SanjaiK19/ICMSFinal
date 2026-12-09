using InsuranceClaimManagement.Enums;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class ClaimReportFilterDto : IValidatableObject
    {
        [EnumDataType(typeof(ClaimStatus))]
        public ClaimStatus? Status { get; set; }

        [Range(1, int.MaxValue)]
        public int? PolicyTypeId { get; set; }

        [DataType(DataType.Date)]
        public DateOnly? FromDate { get; set; }

        [DataType(DataType.Date)]
        public DateOnly? ToDate { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (FromDate.HasValue &&
                ToDate.HasValue &&
                FromDate.Value > ToDate.Value)
            {
                yield return new ValidationResult(
                    "From Date cannot be later than To Date.",
                    new[]
                    {
                        nameof(FromDate),
                        nameof(ToDate)
                    });
            }

            if (Status.HasValue &&
                !Enum.IsDefined(Status.Value))
            {
                yield return new ValidationResult(
                    "Invalid claim status.",
                    new[] { nameof(Status) });
            }
        }
    }
}