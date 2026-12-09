namespace InsuranceClaimManagement.DTOs;

public sealed record ProcessClaimRequest(string SubmissionId);
public sealed record ClaimProcessingOutcome(Guid SubmissionId, int ClaimId, string Status, string Message, string? RecipientEmail);
public sealed class ClaimRequestSnapshot
{
    public Guid SubmissionId { get; set; }
    public int ClaimId { get; set; }
    public int AttemptNumber { get; set; }
    public int PolicyId { get; set; }
    public string PolicyholderId { get; set; } = "";
    public string ClaimReference { get; set; } = "";
    public DateOnly IncidentDate { get; set; }
    public string Description { get; set; } = "";
    public decimal ClaimAmount { get; set; }
    public List<ClaimRequestEvidence> Documents { get; set; } = new();
}
public sealed class ClaimRequestEvidence
{
    public int ClaimDocumentId { get; set; }
    public string BlobName { get; set; } = "";
    public long FileSizeBytes { get; set; }
}
