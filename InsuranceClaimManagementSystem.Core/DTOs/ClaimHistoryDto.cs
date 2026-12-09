namespace InsuranceClaimManagement.DTOs
{
    public class ClaimHistoryDto
    {
        public string? PreviousStatus { get; set; }

        public string NewStatus { get; set; }
            = string.Empty;

        public string? Remarks { get; set; }

        public DateTimeOffset ChangedAt { get; set; }
    }
}