using System.Data;
using System.Text.Json;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InsuranceClaimManagement.Services;

public sealed class ClaimSubmissionProcessor(ApplicationDbContext db, IDocumentStorageService storage)
{
    // A null result means SQL has not committed the submission yet (or the event is orphaned).
    // The caller must retry transient failures. No claim is created from an untrusted event.
    public async Task<ClaimProcessingOutcome?> ProcessAsync(Guid id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var submission = await db.ClaimSubmissions.Include(s => s.Claim).ThenInclude(c => c.Policy)
            .Include(s => s.Documents).SingleOrDefaultAsync(s => s.SubmissionId == id, ct);
        if (submission is null) return null;
        var claim = submission.Claim;
        var recipient = await db.Users.Where(u => u.Id == claim.Policy.PolicyholderId && u.IsActive)
            .Select(u => u.Email).SingleOrDefaultAsync(ct);
        ClaimProcessingOutcome Outcome() => new(id, claim.ClaimId, submission.Status.ToString(), submission.ResultMessage ?? "", recipient);
        // At-least-once delivery: completed submissions are never updated twice.
        if (submission.Status != SubmissionStatus.Pending) { await transaction.CommitAsync(ct); return Outcome(); }
        if (claim.SubmissionVersion != submission.AttemptNumber || claim.Status != ClaimStatus.Processing)
        {
            submission.Status = SubmissionStatus.Superseded;
            submission.ResultMessage = "Submission is no longer current.";
            submission.ProcessedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Outcome();
        }
        var key = $"requests/{id:N}.json";
        if (submission.RequestBlobName != key) throw new InvalidOperationException("Submission blob identity does not match.");
        await using var stream = await storage.OpenReadAsync(key, ct);
        if (stream is null) throw new IOException("Request blob is temporarily unavailable.");
        ClaimRequestSnapshot? snapshot = null;
        string? error = null;
        try { snapshot = await JsonSerializer.DeserializeAsync<ClaimRequestSnapshot>(stream, cancellationToken: ct); }
        catch (JsonException) { error = "Invalid request JSON."; }
        if (error is null && (snapshot is null || snapshot.SubmissionId != id || snapshot.ClaimId != claim.ClaimId ||
            snapshot.AttemptNumber != submission.AttemptNumber || snapshot.PolicyId != claim.PolicyId ||
            snapshot.PolicyholderId != claim.Policy.PolicyholderId || snapshot.ClaimReference != claim.ClaimReference ||
            snapshot.IncidentDate != claim.IncidentDate || snapshot.Description != claim.Description || snapshot.ClaimAmount != claim.ClaimAmount ||
            snapshot.Documents is null || snapshot.Documents.Count == 0 || snapshot.Documents.Count != submission.Documents.Count ||
            snapshot.Documents.Select(d => d.ClaimDocumentId).Distinct().Count() != snapshot.Documents.Count ||
            !snapshot.Documents.All(d => submission.Documents.Any(x => x.ClaimDocumentId == d.ClaimDocumentId && x.BlobName == d.BlobName && x.FileSizeBytes == d.FileSizeBytes))))
            error = "Claim request does not match the recorded submission.";
        if (error is null)
        {
            foreach (var evidence in submission.Documents)
                if (!await storage.ExistsAsync(evidence.BlobName, ct)) { error = "A supporting document is missing."; break; }
        }
        error ??= ClaimRules.Validate(claim.Policy, claim.Policy.PolicyholderId, claim.IncidentDate, claim.ClaimAmount);
        var now = DateTimeOffset.UtcNow;
        claim.Status = error is null ? ClaimStatus.PendingReview : ClaimStatus.Rejected;
        claim.DecisionReason = error;
        if (error is not null) claim.DecidedAt = now;
        claim.UpdatedAt = now;
        submission.Status = error is null ? SubmissionStatus.ValidationPassed : SubmissionStatus.ValidationRejected;
        submission.ResultMessage = error ?? "Business validation successful.";
        submission.ProcessedAt = now;
        db.ClaimStatusHistories.Add(new ClaimStatusHistory { ClaimId = claim.ClaimId,
            PreviousStatus = ClaimStatus.Processing, NewStatus = claim.Status, Remarks = submission.ResultMessage, ChangedAt = now });
        // Coverage is not reserved or paid here. Existing ReviewService rechecks and subtracts on approval.
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Outcome();
    }
}
