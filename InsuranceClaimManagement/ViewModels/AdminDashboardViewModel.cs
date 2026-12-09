namespace InsuranceClaimManagement.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }

        public int ActiveUsers { get; set; }

        public int InactiveUsers { get; set; }

        public int TotalPolicyholders { get; set; }

        public int TotalReviewers { get; set; }

        public int TotalAdministrators { get; set; }
    }
}