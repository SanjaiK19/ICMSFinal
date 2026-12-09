namespace InsuranceClaimManagement.DTOs
{
    public class ReviewerWorkloadDto
    {
        public string ReviewerId { get; set; }
            = string.Empty;

        public string ReviewerName { get; set; }
            = string.Empty;

        public string Email { get; set; }
            = string.Empty;

        public bool IsActive { get; set; }

        public int TotalAssigned { get; set; }

        public int UnderReview { get; set; }

        public int CorrectionRequired { get; set; }

        public int Reviewed { get; set; }

        public int Approved { get; set; }

        public int Rejected { get; set; }
    }
}