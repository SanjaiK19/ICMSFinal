using InsuranceClaimManagement.DTOs;

namespace InsuranceClaimManagement.ViewModels
{
    public class ReviewerDashboardViewModel
    {
        public DashboardSummaryDto Summary { get; set; }
            = new();

        public List<ClaimDto> Claims { get; set; }
            = new();
    }
}