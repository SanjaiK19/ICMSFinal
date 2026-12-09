namespace InsuranceClaimManagement.Enums
{
    public enum ClaimStatus
    {
        Draft = 0,
        Processing = 1,
        PendingReview = 2,
        UnderReview = 3,
        CorrectionRequired = 4,
        Reviewed = 5,
        Approved = 6,
        Rejected = 7,
        ProcessingFailed = 8
    }
}