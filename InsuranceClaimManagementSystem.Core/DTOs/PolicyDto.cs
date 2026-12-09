namespace InsuranceClaimManagement.DTOs
{
    public class PolicyDto
    {
        public int PolicyId { get; set; }

        public string PolicyNumber { get; set; }
            = string.Empty;

        public int PolicyTypeId { get; set; }

        public string PolicyType { get; set; }
            = string.Empty;

        public string PolicyholderId { get; set; }
            = string.Empty;

        public string PolicyholderName { get; set; }
            = string.Empty;

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        public decimal CoverageLimit { get; set; }

        public decimal RemainingLimit { get; set; }

        public decimal UtilizedAmount =>
            CoverageLimit - RemainingLimit;

        public string Status { get; set; }
            = string.Empty;

        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
    }
}