using InsuranceClaimManagement.Enums;
using System.Text.Json.Serialization;

namespace InsuranceClaimManagement.DTOs
{
    public class ClaimReportDto
    {
        public int ClaimId { get; set; }

        public string ClaimReference { get; set; }
            = string.Empty;

        public string PolicyNumber { get; set; }
            = string.Empty;

        public string PolicyType { get; set; }
            = string.Empty;

        public string PolicyholderName { get; set; }
            = string.Empty;

        public DateOnly IncidentDate { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset? SubmittedAt { get; set; }

        public decimal ClaimAmount { get; set; }

        public decimal? ApprovedAmount { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ClaimStatus Status { get; set; }
    }
}