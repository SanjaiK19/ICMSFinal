using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;
using ClaimEntity =
    InsuranceClaimManagement.Models.Claim;

namespace InsuranceClaimManagement.Services
{
    public class ReviewService : IReviewService
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser>
            _userManager;

        private readonly IDocumentStorageService _storage;

        public ReviewService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IDocumentStorageService storage)
        {
            _context = context;
            _userManager = userManager;
            _storage = storage;
        }

        // ==========================================
        // 1. Administrator assigns reviewer
        // ==========================================

        public Task<ServiceResult<bool>> AssignReviewerAsync(
            int claimId,
            AssignReviewerRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken ct = default)
        {
            request.ReviewerId =
                request.ReviewerId?.Trim() ?? string.Empty;

            return ExecuteAsync(async () =>
            {
                var admin = await GetAuthorizedUserAsync(
                    actor, RolesNames.Admin);

                if (admin == null)
                    return Forbidden();

                var error = ServiceValidation.GetError(request);

                if (error != null)
                    return Invalid(error);

                var result = await LoadClaimAsync(
                    claimId, request.RowVersion, null, ct);

                if (!result.Succeeded)
                    return CopyFailure(result);

                var claim = result.Value!;

                if (claim.Status != ClaimStatus.PendingReview &&
                    claim.Status != ClaimStatus.UnderReview)
                {
                    return Conflict(
                        "Only pending or under-review claims " +
                        "can be assigned.");
                }

                var reviewer = await _userManager.FindByIdAsync(
                    request.ReviewerId);

                if (reviewer == null ||
                    !reviewer.IsActive ||
                    await _userManager.IsLockedOutAsync(reviewer) ||
                    !await _userManager.IsInRoleAsync(
                        reviewer, RolesNames.Reviewer))
                {
                    return Invalid(
                        "Select an active, eligible reviewer.");
                }

                // Verify that the latest submission
                // passed initial business validation.

                var submission = await GetLatestSubmissionAsync(
                    claim, ct);

                if (submission == null ||
                    submission.Status !=
                        SubmissionStatus.ValidationPassed)
                {
                    return Conflict(
                        "The latest submission has not " +
                        "passed validation.");
                }

                // Repeated assignment to the same reviewer
                // does not create unnecessary history.

                if (claim.Status == ClaimStatus.UnderReview &&
                    claim.AssignedReviewerId == reviewer.Id)
                {
                    return ServiceResult<bool>.Ok(true);
                }

                var previousStatus = claim.Status;

                claim.AssignedReviewerId = reviewer.Id;

                claim.Status = ClaimStatus.UnderReview;

                AddHistory(
                    claim,
                    previousStatus,
                    ClaimStatus.UnderReview,
                    admin.Id,
                    previousStatus == ClaimStatus.PendingReview
                        ? $"Reviewer assigned: {reviewer.FullName} ({reviewer.Id})."
                        : $"Reviewer reassigned: {reviewer.FullName} ({reviewer.Id}).");

                Touch(claim);

                return ServiceResult<bool>.Ok(true);

            }, ct);
        }

        // ==========================================
        // 2. Reviewer recommendation or correction
        // ==========================================

        public Task<ServiceResult<bool>> ReviewAsync(
            int claimId,
            ClaimReviewRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken ct = default)
        {
            request.Remarks =
                request.Remarks?.Trim() ?? string.Empty;

            return ExecuteAsync(async () =>
            {
                var reviewer = await GetAuthorizedUserAsync(
                    actor, RolesNames.Reviewer);

                if (reviewer == null)
                    return Forbidden();

                var error = ServiceValidation.GetError(request);

                if (error != null)
                    return Invalid(error);

                if (!request.Action.HasValue ||
                    !Enum.IsDefined(request.Action.Value))
                {
                    return Invalid("Invalid review action.");
                }

                var result = await LoadClaimAsync(
                    claimId,
                    request.RowVersion,
                    reviewer.Id,
                    ct);

                if (!result.Succeeded)
                    return CopyFailure(result);

                var claim = result.Value!;

                if (claim.Status != ClaimStatus.UnderReview)
                {
                    return Conflict(
                        "The claim is not currently under review.");
                }

                var submission = await GetLatestSubmissionAsync(
                    claim, ct);

                if (submission == null ||
                    submission.Status !=
                        SubmissionStatus.ValidationPassed)
                {
                    return Conflict(
                        "No validated submission is available.");
                }

                // Request correction.

                if (request.Action ==
                    ReviewerAction.RequestCorrection)
                {
                    claim.Status =
                        ClaimStatus.CorrectionRequired;

                    claim.DecisionReason = request.Remarks;

                    AddHistory(
                        claim,
                        ClaimStatus.UnderReview,
                        ClaimStatus.CorrectionRequired,
                        reviewer.Id,
                        "Document correction requested: " +
                        request.Remarks);

                    Touch(claim);

                    return ServiceResult<bool>.Ok(true);
                }

                // Recommendations require confirmation
                // that evidence has been inspected.

                if (!request.DocumentsVerified)
                {
                    return Invalid(
                        "Confirm that you reviewed the " +
                        "supporting documents.");
                }

                error = await ValidateEvidenceAsync(
                    claim, submission.SubmissionId, ct);

                if (error != null)
                    return Invalid(error);

                string recommendation =
                    request.Action ==
                        ReviewerAction.RecommendApproval
                    ? "Recommend approval"
                    : "Recommend rejection";

                claim.Status = ClaimStatus.Reviewed;

                claim.DecisionReason = null;

                AddHistory(
                    claim,
                    ClaimStatus.UnderReview,
                    ClaimStatus.Reviewed,
                    reviewer.Id,
                    $"{recommendation}: {request.Remarks}");

                Touch(claim);

                // No financial changes during review.

                return ServiceResult<bool>.Ok(true);

            }, ct);
        }

        // ==========================================
        // 3. Administrator final decision
        // ==========================================

        public Task<ServiceResult<bool>> DecideAsync(
            int claimId,
            ClaimDecisionRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken ct = default)
        {
            request.Reason =
                request.Reason?.Trim() ?? string.Empty;

            return ExecuteAsync(async () =>
            {
                var admin = await GetAuthorizedUserAsync(
                    actor, RolesNames.Admin);

                if (admin == null)
                    return Forbidden();

                var error = ServiceValidation.GetError(request);

                if (error != null)
                    return Invalid(error);

                var result = await LoadClaimAsync(
                    claimId, request.RowVersion, null, ct);

                if (!result.Succeeded)
                    return CopyFailure(result);

                var claim = result.Value!;

                // Prevent double approval and rejection
                // of claims that have already been finalized.

                if (claim.Status != ClaimStatus.Reviewed)
                {
                    return Conflict(
                        "Only reviewed claims can receive " +
                        "a final decision.");
                }

                var latestReview = await
                    _context.ClaimStatusHistories
                    .AsNoTracking()
                    .Where(h =>
                        h.ClaimId == claimId &&
                        h.NewStatus == ClaimStatus.Reviewed)
                    .OrderByDescending(h => h.ChangedAt)
                    .ThenByDescending(
                        h => h.ClaimStatusHistoryId)
                    .FirstOrDefaultAsync(ct);

                if (latestReview == null ||
                    string.IsNullOrWhiteSpace(
                        claim.AssignedReviewerId) ||
                    latestReview.ChangedById !=
                        claim.AssignedReviewerId)
                {
                    return Conflict(
                        "A valid reviewer recommendation is required.");
                }

                var submission = await GetLatestSubmissionAsync(
                    claim, ct);

                if (submission == null ||
                    submission.Status !=
                        SubmissionStatus.ValidationPassed)
                {
                    return Conflict(
                        "The latest submission is not validated.");
                }

                if (request.Approve == true)
                {
                    decimal approvedAmount =
                        request.ApprovedAmount!.Value;

                    if (approvedAmount > claim.ClaimAmount)
                    {
                        return Invalid(
                            "Approved amount cannot exceed " +
                            "the requested claim amount.");
                    }

                    // Identify the original claimant from
                    // the immutable draft creation history.

                    var claimantId = await
                        _context.ClaimStatusHistories
                        .Where(h =>
                            h.ClaimId == claimId &&
                            h.NewStatus == ClaimStatus.Draft)
                        .OrderBy(h => h.ChangedAt)
                        .Select(h => h.ChangedById)
                        .FirstOrDefaultAsync(ct);

                    if (string.IsNullOrWhiteSpace(claimantId))
                    {
                        return Conflict(
                            "Original claim ownership could " +
                            "not be verified.");
                    }

                    // Revalidate all original business rules
                    // against the current policy record.

                    error = ClaimRules.Validate(
                        claim.Policy,
                        claimantId,
                        claim.IncidentDate,
                        claim.ClaimAmount);

                    if (error != null)
                        return Invalid(error);

                    // Recheck reference uniqueness.

                    bool duplicate = await _context.Claims
                        .AnyAsync(c =>
                            c.ClaimId != claimId &&
                            c.PolicyId == claim.PolicyId &&
                            c.ClaimReference ==
                                claim.ClaimReference, ct);

                    if (duplicate)
                        return Conflict("Duplicate claim reference.");

                    error = await ValidateEvidenceAsync(
                        claim, submission.SubmissionId, ct);

                    if (error != null)
                        return Invalid(error);

                    // Final coverage validation.

                    if (approvedAmount >
                        claim.Policy.RemainingLimit)
                    {
                        return Conflict(
                            "Insufficient remaining policy coverage.");
                    }

                    // ===================================
                    // CRITICAL FINANCIAL UPDATE
                    // ===================================

                    claim.Policy.RemainingLimit -=
                        approvedAmount;

                    claim.Policy.UpdatedAt =
                        DateTimeOffset.UtcNow;

                    claim.ApprovedAmount = approvedAmount;

                    claim.Status = ClaimStatus.Approved;

                    AddHistory(
                        claim,
                        ClaimStatus.Reviewed,
                        ClaimStatus.Approved,
                        admin.Id,
                        $"Approved amount: {approvedAmount:F2}. " +
                        request.Reason);
                }
                else
                {
                    // Rejection does not deduct coverage.

                    claim.ApprovedAmount = null;

                    claim.Status = ClaimStatus.Rejected;

                    AddHistory(
                        claim,
                        ClaimStatus.Reviewed,
                        ClaimStatus.Rejected,
                        admin.Id,
                        "Claim rejected: " + request.Reason);
                }

                claim.DecisionReason = request.Reason;

                claim.DecidedAt = DateTimeOffset.UtcNow;

                Touch(claim);

                // The shared transaction helper will save
                // claim, policy and history together.

                return ServiceResult<bool>.Ok(true);

            }, ct);
        }

        // ==========================================
        // 4. Load claim and verify RowVersion
        // ==========================================

        private async Task<ServiceResult<ClaimEntity>>
            LoadClaimAsync(
                int claimId,
                string? rowVersion,
                string? assignedReviewerId,
                CancellationToken ct)
        {
            var version = new byte[8];

            if (string.IsNullOrWhiteSpace(rowVersion) ||
                !Convert.TryFromBase64String(
                    rowVersion, version, out int written) ||
                written != 8)
            {
                return ServiceResult<ClaimEntity>.Fail(
                    ServiceStatus.ValidationError,
                    "A valid RowVersion is required.");
            }

            var query = _context.Claims
                .AsTracking()
                .Include(c => c.Policy)
                .AsQueryable();

            // Scope reviewer operations to assigned claims.

            if (assignedReviewerId != null)
            {
                query = query.Where(c =>
                    c.AssignedReviewerId ==
                        assignedReviewerId);
            }

            var claim = await query.FirstOrDefaultAsync(
                c => c.ClaimId == claimId, ct);

            if (claim == null)
            {
                return ServiceResult<ClaimEntity>.Fail(
                    ServiceStatus.NotFound,
                    "Claim not found.");
            }

            if (!claim.RowVersion.SequenceEqual(version))
            {
                return ServiceResult<ClaimEntity>.Fail(
                    ServiceStatus.Conflict,
                    "The claim has changed. Reload and retry.");
            }

            _context.Entry(claim)
                .Property(c => c.RowVersion)
                .OriginalValue = version;

            return ServiceResult<ClaimEntity>.Ok(claim);
        }

        // ==========================================
        // 5. Retrieve latest submission
        // ==========================================

        private Task<ClaimSubmission?>
            GetLatestSubmissionAsync(
                ClaimEntity claim,
                CancellationToken ct)
        {
            return _context.ClaimSubmissions
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.ClaimId == claim.ClaimId &&
                    s.AttemptNumber ==
                        claim.SubmissionVersion, ct);
        }

        // ==========================================
        // 6. Verify current supporting evidence
        // ==========================================

        private async Task<string?> ValidateEvidenceAsync(
            ClaimEntity claim,
            Guid submissionId,
            CancellationToken ct)
        {
            var documents = await _context.ClaimDocuments
                .AsNoTracking()
                .Where(d =>
                    d.ClaimId == claim.ClaimId &&
                    d.SubmissionId == submissionId)
                .ToListAsync(ct);

            if (documents.Count == 0)
            {
                return "The latest submission has no " +
                       "supporting documents.";
            }

            foreach (var document in documents)
            {
                if (!await _storage.ExistsAsync(
                    document.BlobName, ct))
                {
                    return "Supporting document content " +
                           "is unavailable.";
                }
            }

            return null;
        }

        // ==========================================
        // 7. Verify actual account and role
        // ==========================================

        private async Task<ApplicationUser?>
            GetAuthorizedUserAsync(
                ClaimsPrincipal actor,
                string role)
        {
            if (actor.Identity?.IsAuthenticated != true ||
                !actor.IsInRole(role))
            {
                return null;
            }

            var user = await _userManager.GetUserAsync(actor);

            if (user == null ||
                !user.IsActive ||
                await _userManager.IsLockedOutAsync(user) ||
                !await _userManager.IsInRoleAsync(user, role))
            {
                return null;
            }

            return user;
        }

        // ==========================================
        // 8. Atomic database transaction
        // ==========================================

        private async Task<ServiceResult<bool>> ExecuteAsync(
            Func<Task<ServiceResult<bool>>> operation,
            CancellationToken ct)
        {
            try
            {
                await using var transaction =
                    await _context.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable, ct);

                var result = await operation();

                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync(ct);

                    _context.ChangeTracker.Clear();

                    return result;
                }

                await _context.SaveChangesAsync(ct);

                await transaction.CommitAsync(ct);

                return result;
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();

                return Conflict(
                    "Another operation changed the claim " +
                    "or policy. Reload and retry.");
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      (sql.Number == 1205 ||
                       sql.Number == 2601 ||
                       sql.Number == 2627 ||
                       sql.Number == 547))
            {
                _context.ChangeTracker.Clear();

                return Conflict(
                    "A concurrent operation or database " +
                    "constraint prevented the update.");
            }
            catch (SqlException ex)
                when (ex.Number == 1205)
            {
                _context.ChangeTracker.Clear();

                return Conflict(
                    "A concurrent database operation occurred. " +
                    "Reload and retry.");
            }
        }

        // ==========================================
        // 9. Status history
        // ==========================================

        private void AddHistory(
            ClaimEntity claim,
            ClaimStatus previous,
            ClaimStatus next,
            string actorId,
            string remarks)
        {
            _context.ClaimStatusHistories.Add(
                new ClaimStatusHistory
                {
                    ClaimId = claim.ClaimId,

                    PreviousStatus = previous,

                    NewStatus = next,

                    ChangedById = actorId,

                    Remarks = remarks,

                    ChangedAt = DateTimeOffset.UtcNow
                });
        }

        private void Touch(ClaimEntity claim)
        {
            claim.UpdatedAt = DateTimeOffset.UtcNow;

            _context.Entry(claim)
                .Property(c => c.UpdatedAt)
                .IsModified = true;
        }

        // ==========================================
        // 10. Result helpers
        // ==========================================

        private static ServiceResult<bool> Invalid(
            string message)
        {
            return ServiceResult<bool>.Fail(
                ServiceStatus.ValidationError, message);
        }

        private static ServiceResult<bool> Conflict(
            string message)
        {
            return ServiceResult<bool>.Fail(
                ServiceStatus.Conflict, message);
        }

        private static ServiceResult<bool> Forbidden()
        {
            return ServiceResult<bool>.Fail(
                ServiceStatus.Forbidden,
                "You are not authorized for this operation.");
        }

        private static ServiceResult<bool> CopyFailure(
            ServiceResult<ClaimEntity> result)
        {
            return ServiceResult<bool>.Fail(
                result.Status,
                result.Error ?? "Operation failed.");
        }
    }
}