using InsuranceClaimManagement.Enums;

namespace InsuranceClaimManagement.DTOs
{
    public class DashboardSummaryDto
    {
        public string Role { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        // Administrator statistics

        public int? TotalUsers { get; set; }

        public int? ActiveUsers { get; set; }

        public int? InactiveUsers =>
            TotalUsers - ActiveUsers;

        public int? TotalPolicyholders { get; set; }

        public int? TotalReviewers { get; set; }

        public int? TotalAdministrators { get; set; }

        // Policy statistics

        public int? TotalPolicies { get; set; }

        public decimal? TotalCoverage { get; set; }

        public decimal? RemainingCoverage { get; set; }

        public decimal? UtilizedCoverage =>
            TotalCoverage - RemainingCoverage;

        // Claim statistics

        public int TotalClaims { get; set; }

        public decimal TotalClaimAmount { get; set; }

        public decimal TotalApprovedAmount { get; set; }

        public List<ClaimStatusMetricDto> StatusCounts
        { get; set; } = new();

        public List<PolicyTypeAmountDto> ApprovedByPolicyType
        { get; set; } = new();

        public int DraftClaims =>
            CountFor(ClaimStatus.Draft);

        public int PendingClaims =>
            CountFor(ClaimStatus.PendingReview);

        public int UnderReviewClaims =>
            CountFor(ClaimStatus.UnderReview);

        public int CorrectionClaims =>
            CountFor(ClaimStatus.CorrectionRequired);

        public int ReviewedClaims =>
            CountFor(ClaimStatus.Reviewed);

        public int ApprovedClaims =>
            CountFor(ClaimStatus.Approved);

        public int RejectedClaims =>
            CountFor(ClaimStatus.Rejected);

        public int CountFor(ClaimStatus status)
        {
            return StatusCounts
                .FirstOrDefault(s =>
                    s.Status == status.ToString())
                ?.Count ?? 0;
        }
    }

    public class ClaimStatusMetricDto
    {
        public string Status { get; set; } = string.Empty;

        public int Count { get; set; }
    }

    public class PolicyTypeAmountDto
    {
        public string PolicyType { get; set; }
            = string.Empty;

        public decimal ApprovedAmount { get; set; }
    }
}