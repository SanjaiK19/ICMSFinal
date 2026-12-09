using InsuranceClaimManagement.Enums;
using System.Text.Json.Serialization;

namespace InsuranceClaimManagement.DTOs
{
    public class PolicyUtilizationDto
    {
        public int PolicyId { get; set; }

        public string PolicyNumber { get; set; }
            = string.Empty;

        public string PolicyType { get; set; }
            = string.Empty;

        public string PolicyholderName { get; set; }
            = string.Empty;

        public decimal CoverageLimit { get; set; }

        public decimal RemainingLimit { get; set; }

        public decimal UtilizedAmount =>
            CoverageLimit - RemainingLimit;

        public decimal UtilizationPercentage =>
            CoverageLimit > 0
                ? Math.Round(
                    UtilizedAmount / CoverageLimit * 100, 2)
                : 0;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public PolicyStatus Status { get; set; }
    }
}