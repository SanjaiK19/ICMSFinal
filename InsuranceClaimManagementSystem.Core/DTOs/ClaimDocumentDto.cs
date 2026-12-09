namespace InsuranceClaimManagement.DTOs
{
    public class ClaimDocumentDto
    {
        public int ClaimDocumentId { get; set; }

        public string OriginalFileName { get; set; }
            = string.Empty;

        public string ContentType { get; set; }
            = string.Empty;

        public long FileSizeBytes { get; set; }

        public DateTimeOffset UploadedAt { get; set; }

        public Guid? SubmissionId { get; set; }
    }
}