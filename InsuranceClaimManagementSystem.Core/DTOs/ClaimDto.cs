using InsuranceClaimManagement.DTOs;

namespace InsuranceClaimManagement.DTOs
{
    public class ClaimDto
    {
        public int ClaimId { get; set; }

        public string ClaimReference { get; set; }
            = string.Empty;

        public int PolicyId { get; set; }

        public string PolicyNumber { get; set; }
            = string.Empty;

        public DateOnly IncidentDate { get; set; }

        public string Description { get; set; }
            = string.Empty;

        public decimal ClaimAmount { get; set; }

        public decimal? ApprovedAmount { get; set; }

        public decimal RemainingPolicyLimit { get; set; }

        public string Status { get; set; }
            = string.Empty;

        public string? DecisionReason { get; set; }

        public string? AssignedReviewerId { get; set; }

        public int SubmissionVersion { get; set; }

        public Guid? LatestSubmissionId { get; set; }

        public DateTimeOffset? SubmittedAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public string RowVersion { get; set; }
            = string.Empty;

        public List<ClaimDocumentDto> Documents { get; set; }
            = new();

        public List<ClaimHistoryDto> StatusHistory { get; set; }
            = new();
    }
}