using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;
using System.Text.Json;
using ClaimEntity =
    InsuranceClaimManagement.Models.Claim;

namespace InsuranceClaimManagement.Services
{
    public class ClaimService : IClaimService
    {
        private const long MaxFileSize = 5 * 1024 * 1024;

        private const int MaxDocuments = 5;

        private readonly ApplicationDbContext _context;

        private readonly IDocumentStorageService _storage;
        private readonly bool _azureProcessing;

        public ClaimService(
            ApplicationDbContext context,
            IDocumentStorageService storage, IConfiguration configuration)
        {
            _context = context;
            _storage = storage;
            _azureProcessing = string.Equals(configuration["Processing:Mode"], "Azure", StringComparison.OrdinalIgnoreCase);
        }


        // ==========================================
        // 1. Get All Permitted Claims
        // ==========================================

        public async Task<ServiceResult<List<ClaimDto>>>
            GetAllAsync(
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var query = GetVisibleClaims(actor);

            if (query == null)
                return Forbidden<List<ClaimDto>>();

            var claims = await query
                .Include(c => c.Policy)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync(ct);

            return ServiceResult<List<ClaimDto>>.Ok(
                claims.Select(MapToDto).ToList());
        }


        // ==========================================
        // 2. Get Claim Details
        // ==========================================

        public async Task<ServiceResult<ClaimDto>>
            GetByIdAsync(
                int id,
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var query = GetVisibleClaims(actor);

            if (query == null)
                return Forbidden<ClaimDto>();

            var claim = await IncludeDetails(query)
                .FirstOrDefaultAsync(
                    c => c.ClaimId == id, ct);

            if (claim == null)
                return NotFound<ClaimDto>();

            return ServiceResult<ClaimDto>.Ok(
                MapToDto(claim));
        }


        // ==========================================
        // 3. Create Draft Claim
        // ==========================================

        public async Task<ServiceResult<ClaimDto>>
            CreateAsync(
                CreateClaimRequestDto request,
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var userId = GetPolicyholderId(actor);

            if (userId == null)
                return Forbidden<ClaimDto>();

            Normalize(request);

            var error = ServiceValidation.GetError(request);

            if (error != null)
                return Invalid<ClaimDto>(error);

            return await WriteAsync(async () =>
            {
                var policy = await _context.Policies
                    .FirstOrDefaultAsync(p =>
                        p.PolicyId == request.PolicyId &&
                        p.PolicyholderId == userId, ct);

                if (policy == null)
                {
                    return ServiceResult<ClaimDto>.Fail(
                        ServiceStatus.NotFound,
                        "Insurance policy not found.");
                }

                error = ClaimRules.Validate(
                    policy,
                    userId,
                    request.IncidentDate!.Value,
                    request.ClaimAmount);

                if (error != null)
                    return Invalid<ClaimDto>(error);

                bool duplicate = await _context.Claims
                    .AnyAsync(c =>
                        c.PolicyId == request.PolicyId &&
                        c.ClaimReference ==
                            request.ClaimReference, ct);

                if (duplicate)
                {
                    return Conflict<ClaimDto>(
                        "Claim reference already exists " +
                        "for this policy.");
                }

                var claim = new ClaimEntity
                {
                    PolicyId = policy.PolicyId,
                    Policy = policy,

                    ClaimReference = request.ClaimReference,

                    IncidentDate = request.IncidentDate.Value,

                    Description = request.Description,

                    ClaimAmount = request.ClaimAmount,

                    Status = ClaimStatus.Draft,

                    SubmissionVersion = 0,

                    CreatedAt = DateTimeOffset.UtcNow
                };

                AddHistory(
                    claim,
                    null,
                    ClaimStatus.Draft,
                    userId,
                    "Draft claim created.");

                _context.Claims.Add(claim);

                await _context.SaveChangesAsync(ct);

                return ServiceResult<ClaimDto>.Ok(
                    MapToDto(claim));

            }, ct);
        }


        // ==========================================
        // 4. Update Draft Claim
        // ==========================================

        public async Task<ServiceResult<ClaimDto>>
            UpdateAsync(
                int id,
                UpdateClaimRequestDto request,
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var userId = GetPolicyholderId(actor);

            if (userId == null)
                return Forbidden<ClaimDto>();

            Normalize(request);

            var error = ServiceValidation.GetError(request);

            if (error != null)
                return Invalid<ClaimDto>(error);

            return await WriteAsync(async () =>
            {
                var existing = await GetDraftAsync(id, userId, request.RowVersion, ct,allowCorrection: true);

                if (!existing.Succeeded)
                    return CopyFailure<ClaimDto, ClaimEntity>(
                        existing);

                var claim = existing.Value!;

                error = ClaimRules.Validate(
                    claim.Policy,
                    userId,
                    request.IncidentDate!.Value,
                    request.ClaimAmount);

                if (error != null)
                    return Invalid<ClaimDto>(error);

                bool duplicate = await _context.Claims
                    .AnyAsync(c =>
                        c.PolicyId == claim.PolicyId &&
                        c.ClaimId != id &&
                        c.ClaimReference ==
                            request.ClaimReference, ct);

                if (duplicate)
                {
                    return Conflict<ClaimDto>(
                        "Claim reference already exists " +
                        "for this policy.");
                }

                claim.ClaimReference =
                    request.ClaimReference;

                claim.IncidentDate =
                    request.IncidentDate.Value;

                claim.Description =
                    request.Description;

                claim.ClaimAmount =
                    request.ClaimAmount;

                Touch(claim);

                await _context.SaveChangesAsync(ct);

                return ServiceResult<ClaimDto>.Ok(
                    MapToDto(claim));

            }, ct);
        }


        // ==========================================
        // 5. Delete Draft Claim
        // ==========================================

        public async Task<ServiceResult<bool>>
            DeleteAsync(
                int id,
                string? rowVersion,
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var userId = GetPolicyholderId(actor);

            if (userId == null)
                return Forbidden<bool>();

            var storageKeys = new List<string>();

            var result = await WriteAsync(async () =>
            {
                var existing = await GetDraftAsync(
                    id, userId, rowVersion, ct);

                if (!existing.Succeeded)
                    return CopyFailure<bool, ClaimEntity>(
                        existing);

                var claim = existing.Value!;

                // Never delete previously submitted claims.

                if (claim.Submissions.Any() ||
                    claim.SubmissionVersion != 0 ||
                    await _context.ClaimReviews.AnyAsync(
                        r => r.ClaimId == id, ct))
                {
                    return Conflict<bool>(
                        "Claims with submission or review " +
                        "history cannot be deleted.");
                }

                storageKeys.AddRange(
                    claim.Documents.Select(d => d.BlobName));

                // Our database uses restricted deletion,
                // so explicitly remove draft dependents.

                _context.ClaimDocuments.RemoveRange(
                    claim.Documents);

                _context.ClaimStatusHistories.RemoveRange(
                    claim.StatusHistories);

                _context.Claims.Remove(claim);

                await _context.SaveChangesAsync(ct);

                return ServiceResult<bool>.Ok(true);

            }, ct);

            // Delete files only after SQL commit.

            if (result.Succeeded)
            {
                foreach (var key in storageKeys)
                {
                    await _storage.DeleteIfExistsAsync(
                        key, CancellationToken.None);
                }
            }

            return result;
        }


        // ==========================================
        // 6. Upload Supporting Document
        // ==========================================

        public async Task<ServiceResult<ClaimDto>>
            UploadDocumentAsync(
                int id,
                IFormFile? file,
                string? rowVersion,
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var userId = GetPolicyholderId(actor);

            if (userId == null)
                return Forbidden<ClaimDto>();

            if (file == null || file.Length == 0)
            {
                return Invalid<ClaimDto>(
                    "Select a supporting document.");
            }

            if (file.Length > MaxFileSize)
            {
                return Invalid<ClaimDto>(
                    "Maximum document size is 5 MB.");
            }

            // Remove any client-supplied directory path.

            var originalName = Path.GetFileName(
                file.FileName.Replace('\\', '/'));

            if (string.IsNullOrWhiteSpace(originalName) ||
                originalName.Length > 255 ||
                originalName.Any(char.IsControl))
            {
                return Invalid<ClaimDto>(
                    "Invalid document filename.");
            }

            var extension = Path.GetExtension(originalName)
                .ToLowerInvariant();

            string? contentType = extension switch
            {
                ".pdf" => "application/pdf",
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                _ => null
            };

            if (contentType == null)
            {
                return Invalid<ClaimDto>(
                    "Only PDF, JPG, JPEG and PNG are allowed.");
            }

            // Buffered upload is bounded to 5 MB.

            var bytes = new byte[(int)file.Length];

            await using (var input = file.OpenReadStream())
            {
                await input.ReadExactlyAsync(
                    bytes.AsMemory(), ct);
            }

            // Do not trust the browser's ContentType.

            if (!HasValidSignature(extension, bytes))
            {
                return Invalid<ClaimDto>(
                    "File contents do not match " +
                    "the selected document format.");
            }

            return await WriteAsync(async () =>
            {
                var existing = await GetDraftAsync(
                    id, userId, rowVersion, ct, allowCorrection: true);

                if (!existing.Succeeded)
                    return CopyFailure<ClaimDto, ClaimEntity>(
                        existing);

                var claim = existing.Value!;

                if (claim.Documents.Count(d => !d.SubmissionId.HasValue) >= MaxDocuments)
                {
                    return Invalid<ClaimDto>("A maximum of five new documents " + "is allowed per submission attempt.");
                }

                var key =
                    $"evidence/{Guid.NewGuid():N}{extension}";

                await _storage.SaveAsync(
                    key, bytes, ct);

                var document = new ClaimDocument
                {
                    ClaimId = claim.ClaimId,

                    OriginalFileName = originalName,

                    BlobName = key,

                    ContentType = contentType,

                    FileSizeBytes = bytes.LongLength,

                    UploadedAt = DateTimeOffset.UtcNow
                };

                claim.Documents.Add(document);

                _context.ClaimDocuments.Add(document);

                // Uploading evidence also changes
                // the parent claim's concurrency version.

                Touch(claim);

                await _context.SaveChangesAsync(ct);

                return ServiceResult<ClaimDto>.Ok(
                    MapToDto(claim));

            }, ct);
        }


        // ==========================================
        // 7. Remove Supporting Document
        // ==========================================

        public async Task<ServiceResult<ClaimDto>>
            RemoveDocumentAsync(
                int id,
                int documentId,
                string? rowVersion,
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var userId = GetPolicyholderId(actor);

            if (userId == null)
                return Forbidden<ClaimDto>();

            string? storageKey = null;

            var result = await WriteAsync(async () =>
            {
                var existing = await GetDraftAsync(id, userId, rowVersion, ct,allowCorrection: true);

                if (!existing.Succeeded)
                    return CopyFailure<ClaimDto, ClaimEntity>(
                        existing);

                var claim = existing.Value!;

                var document = claim.Documents
                    .FirstOrDefault(d =>
                        d.ClaimDocumentId == documentId);

                if (document == null)
                {
                    return ServiceResult<ClaimDto>.Fail(
                        ServiceStatus.NotFound,
                        "Supporting document not found.");
                }

                if (document.SubmissionId.HasValue)
                {
                    return Conflict<ClaimDto>(
                        "Submitted evidence cannot be removed.");
                }

                storageKey = document.BlobName;

                _context.ClaimDocuments.Remove(document);

                claim.Documents.Remove(document);

                Touch(claim);

                await _context.SaveChangesAsync(ct);

                return ServiceResult<ClaimDto>.Ok(
                    MapToDto(claim));

            }, ct);

            if (result.Succeeded && storageKey != null)
            {
                await _storage.DeleteIfExistsAsync(
                    storageKey, CancellationToken.None);
            }

            return result;
        }


        // ==========================================
        // 8. Download Supporting Document
        // ==========================================

        public async Task<ServiceResult<ClaimFileDownload>>
            DownloadDocumentAsync(
                int id,
                int documentId,
                ClaimsPrincipal actor,
                CancellationToken ct = default)
        {
            var query = GetVisibleClaims(actor);

            if (query == null)
                return Forbidden<ClaimFileDownload>();

            // Ownership is checked before opening any file.

            var document = await query
                .Where(c => c.ClaimId == id)
                .SelectMany(c => c.Documents)
                .FirstOrDefaultAsync(d =>
                    d.ClaimDocumentId == documentId, ct);

            if (document == null)
            {
                return ServiceResult<ClaimFileDownload>.Fail(
                    ServiceStatus.NotFound,
                    "Supporting document not found.");
            }

            var stream = await _storage.OpenReadAsync(
                document.BlobName, ct);

            if (stream == null)
            {
                return ServiceResult<ClaimFileDownload>.Fail(
                    ServiceStatus.NotFound,
                    "Document content is unavailable.");
            }

            return ServiceResult<ClaimFileDownload>.Ok(
                new ClaimFileDownload(
                    stream,
                    document.OriginalFileName));
        }


        // ==========================================
        // 9. Submit and Validate Claim Locally
        // ==========================================

        public async Task<ServiceResult<ClaimDto>>
    SubmitAsync(
        int id,
        string? rowVersion,
        ClaimsPrincipal actor,
        CancellationToken ct = default)
        {
            var userId = GetPolicyholderId(actor);

            if (userId == null)
                return Forbidden<ClaimDto>();

            return await WriteAsync(async () =>
            {
                var existing = await GetDraftAsync(
                    id,
                    userId,
                    rowVersion,
                    ct,
                    allowCorrection: true);

                if (!existing.Succeeded)
                {
                    return CopyFailure<ClaimDto, ClaimEntity>(
                        existing);
                }

                var claim = existing.Value!;

                var previousStatus = claim.Status;

                bool isResubmission =
                    previousStatus ==
                        ClaimStatus.CorrectionRequired;

                // Only new evidence belongs to this attempt.

                var newDocuments = claim.Documents
                    .Where(d => !d.SubmissionId.HasValue)
                    .ToList();

                if (newDocuments.Count == 0)
                {
                    return Invalid<ClaimDto>(
                        isResubmission
                            ? "Upload corrected supporting documents " +
                              "before resubmitting."
                            : "Upload at least one supporting " +
                              "document before submitting.");
                }

                foreach (var document in newDocuments)
                {
                    if (!await _storage.ExistsAsync(
                        document.BlobName, ct))
                    {
                        return Invalid<ClaimDto>(
                            "A supporting document is missing. " +
                            "Remove it and upload it again.");
                    }
                }

                // Each submission gets a new unique ID.

                var submissionId = Guid.NewGuid();

                var requestKey =
                    $"requests/{submissionId:N}.json";

                var now = DateTimeOffset.UtcNow;

                claim.SubmissionVersion++;

                claim.SubmittedAt = now;

                // Corrected claims return to the admin queue.
                // An administrator will assign the reviewer again.

                claim.AssignedReviewerId = null;

                claim.DecisionReason = null;

                var requestSnapshot = new
                {
                    SubmissionId = submissionId,

                    ClaimId = claim.ClaimId,

                    AttemptNumber = claim.SubmissionVersion,

                    PolicyId = claim.PolicyId,

                    PolicyNumber = claim.Policy.PolicyNumber,

                    PolicyholderId = userId,

                    ClaimReference = claim.ClaimReference,

                    IncidentDate = claim.IncidentDate,

                    Description = claim.Description,

                    ClaimAmount = claim.ClaimAmount,

                    SubmittedAt = now,

                    IsResubmission = isResubmission,

                    Documents = newDocuments.Select(d => new
                    {
                        d.ClaimDocumentId,
                        d.BlobName,
                        d.OriginalFileName,
                        d.ContentType,
                        d.FileSizeBytes
                    }).ToArray()
                };

                var requestBytes =
                    JsonSerializer.SerializeToUtf8Bytes(
                        requestSnapshot);

                await _storage.SaveAsync(
                    requestKey, requestBytes, ct);

                var submission = new ClaimSubmission
                {
                    SubmissionId = submissionId,

                    ClaimId = claim.ClaimId,

                    AttemptNumber = claim.SubmissionVersion,

                    RequestBlobName = requestKey,

                    Status = SubmissionStatus.Pending,

                    CreatedAt = now
                };

                claim.Submissions.Add(submission);

                _context.ClaimSubmissions.Add(submission);

                // Previous documents remain associated
                // with their original submission attempts.

                foreach (var document in newDocuments)
                {
                    document.SubmissionId = submissionId;

                    document.Submission = submission;
                }

                claim.Status = ClaimStatus.Processing;

                AddHistory(
                    claim,
                    previousStatus,
                    ClaimStatus.Processing,
                    userId,
                    isResubmission
                        ? "Corrected documents resubmitted."
                        : "Claim submitted for validation.");

                // Azure mode leaves the submission pending for Event Grid -> Logic App -> Function.
                // Local mode preserves the original synchronous development workflow.
                if (!_azureProcessing)
                {
                    // Local validation processor.

                    var validationError = ClaimRules.Validate(
                        claim.Policy,
                        userId,
                        claim.IncidentDate,
                        claim.ClaimAmount);

                    if (validationError == null)
                    {
                        claim.Status = ClaimStatus.PendingReview;

                        submission.Status =
                            SubmissionStatus.ValidationPassed;

                        submission.ResultMessage =
                            "Business validation successful.";

                        AddHistory(
                            claim,
                            ClaimStatus.Processing,
                            ClaimStatus.PendingReview,
                            null,
                            submission.ResultMessage);
                    }
                    else
                    {
                        claim.Status = ClaimStatus.Rejected;

                        claim.DecisionReason = validationError;

                        claim.DecidedAt = DateTimeOffset.UtcNow;

                        submission.Status =
                            SubmissionStatus.ValidationRejected;

                        submission.ResultMessage = validationError;

                        AddHistory(
                            claim,
                            ClaimStatus.Processing,
                            ClaimStatus.Rejected,
                            null,
                            validationError);
                    }

                    submission.ProcessedAt =
                        DateTimeOffset.UtcNow;
                }

                Touch(claim);

                await _context.SaveChangesAsync(ct);

                return ServiceResult<ClaimDto>.Ok(
                    MapToDto(claim));

            }, ct);
        }


        // ==========================================
        // 10. Claim Ownership Authorization
        // ==========================================

        private IQueryable<ClaimEntity>? GetVisibleClaims(
    ClaimsPrincipal actor)
        {
            if (actor.Identity?.IsAuthenticated != true)
                return null;

            var query = _context.Claims.AsNoTracking();

            // Administrator sees all claims.

            if (actor.IsInRole(RolesNames.Admin))
                return query;

            var userId = actor.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return null;

            // Policyholder sees only their own claims.

            if (actor.IsInRole(RolesNames.Policyholder))
            {
                return query.Where(c =>
                    c.Policy.PolicyholderId == userId);
            }

            // Reviewer sees only assigned claims.

            if (actor.IsInRole(RolesNames.Reviewer))
            {
                return query.Where(c =>
                    c.AssignedReviewerId == userId &&
                    c.Status != ClaimStatus.Draft &&
                    c.Status != ClaimStatus.Processing);
            }

            return null;
        }

        private static string? GetPolicyholderId(
            ClaimsPrincipal actor)
        {
            if (actor.Identity?.IsAuthenticated != true ||
                !actor.IsInRole(RolesNames.Policyholder))
            {
                return null;
            }

            var userId = actor.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return string.IsNullOrWhiteSpace(userId)
                ? null
                : userId;
        }


        // ==========================================
        // 11. Retrieve an Editable Draft
        // ==========================================

        private async Task<ServiceResult<ClaimEntity>>
    GetDraftAsync(
        int id,
        string userId,
        string? rowVersion,
        CancellationToken ct,
        bool allowCorrection = false)
        {
            var originalVersion = new byte[8];

            if (string.IsNullOrWhiteSpace(rowVersion) ||
                !Convert.TryFromBase64String(
                    rowVersion,
                    originalVersion,
                    out int written) ||
                written != 8)
            {
                return Invalid<ClaimEntity>(
                    "A valid RowVersion is required.");
            }

            var claim = await IncludeDetails(
                    _context.Claims.AsTracking())
                .FirstOrDefaultAsync(c =>
                    c.ClaimId == id &&
                    c.Policy.PolicyholderId == userId, ct);

            if (claim == null)
                return NotFound<ClaimEntity>();

            bool editable =
                claim.Status == ClaimStatus.Draft ||
                (allowCorrection &&
                 claim.Status == ClaimStatus.CorrectionRequired);

            if (!editable)
            {
                return Conflict<ClaimEntity>(
                    "The current claim status does not " +
                    "allow this operation.");
            }

            if (!claim.RowVersion.SequenceEqual(
                originalVersion))
            {
                return Conflict<ClaimEntity>(
                    "This claim has changed. Reload and retry.");
            }

            _context.Entry(claim)
                .Property(c => c.RowVersion)
                .OriginalValue = originalVersion;

            return ServiceResult<ClaimEntity>.Ok(claim);
        }

        private static IQueryable<ClaimEntity> IncludeDetails(
            IQueryable<ClaimEntity> query)
        {
            return query
                .Include(c => c.Policy)
                .Include(c => c.Documents)
                .Include(c => c.StatusHistories)
                .Include(c => c.Submissions)
                .AsSplitQuery();
        }


        // ==========================================
        // 12. Transaction and Concurrency Handling
        // ==========================================

        private async Task<ServiceResult<T>> WriteAsync<T>(
            Func<Task<ServiceResult<T>>> operation,
            CancellationToken ct)
        {
            try
            {
                await using var transaction =
                    await _context.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable, ct);

                var result = await operation();

                if (result.Succeeded)
                {
                    await transaction.CommitAsync(ct);
                }
                else
                {
                    await transaction.RollbackAsync(ct);

                    _context.ChangeTracker.Clear();
                }

                return result;
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();

                return Conflict<T>(
                    "The claim changed during this operation. " +
                    "Reload and retry.");
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                     (sql.Number == 2601 ||
                      sql.Number == 2627 ||
                      sql.Number == 547 ||
                      sql.Number == 1205))
            {
                _context.ChangeTracker.Clear();

                return Conflict<T>(
                    "The operation conflicts with existing data " +
                    "or another concurrent request.");
            }
            catch (SqlException ex)
                when (ex.Number == 1205)
            {
                _context.ChangeTracker.Clear();

                return Conflict<T>(
                    "A concurrent database operation occurred. " +
                    "Reload and retry.");
            }
        }

        private void Touch(ClaimEntity claim)
        {
            claim.UpdatedAt = DateTimeOffset.UtcNow;

            _context.Entry(claim)
                .Property(c => c.UpdatedAt)
                .IsModified = true;
        }


        // ==========================================
        // 13. Status History
        // ==========================================

        private static void AddHistory(
            ClaimEntity claim,
            ClaimStatus? previousStatus,
            ClaimStatus newStatus,
            string? changedById,
            string remarks)
        {
            var changedAt = DateTimeOffset.UtcNow;

            // Ensure deterministic history ordering.

            if (claim.StatusHistories.Any())
            {
                var lastChanged = claim.StatusHistories
                    .Max(h => h.ChangedAt);

                if (changedAt <= lastChanged)
                    changedAt = lastChanged.AddTicks(1);
            }

            claim.StatusHistories.Add(
                new ClaimStatusHistory
                {
                    PreviousStatus = previousStatus,

                    NewStatus = newStatus,

                    ChangedById = changedById,

                    Remarks = remarks,

                    ChangedAt = changedAt
                });
        }


        // ==========================================
        // 14. File Signature Validation
        // ==========================================

        private static bool HasValidSignature(
            string extension,
            byte[] bytes)
        {
            return extension switch
            {
                ".pdf" => bytes.Take(5).SequenceEqual(
                    new byte[]
                    {
                        0x25, 0x50, 0x44, 0x46, 0x2D
                    }),

                ".jpg" or ".jpeg" =>
                    bytes.Take(3).SequenceEqual(
                        new byte[]
                        {
                            0xFF, 0xD8, 0xFF
                        }),

                ".png" => bytes.Take(8).SequenceEqual(
                    new byte[]
                    {
                        0x89, 0x50, 0x4E, 0x47,
                        0x0D, 0x0A, 0x1A, 0x0A
                    }),

                _ => false
            };
        }

        // ==========================================
        // 15. Convert Claim to DTO
        // ==========================================

        private static ClaimDto MapToDto(
            ClaimEntity claim)
        {
            return new ClaimDto
            {
                ClaimId = claim.ClaimId,

                ClaimReference = claim.ClaimReference,

                PolicyId = claim.PolicyId,

                PolicyNumber = claim.Policy.PolicyNumber,

                IncidentDate = claim.IncidentDate,

                Description = claim.Description,

                ClaimAmount = claim.ClaimAmount,

                ApprovedAmount = claim.ApprovedAmount,

                RemainingPolicyLimit =
                    claim.Policy.RemainingLimit,

                Status = claim.Status.ToString(),

                DecisionReason = claim.DecisionReason,

                AssignedReviewerId =
                    claim.AssignedReviewerId,

                SubmissionVersion =
                    claim.SubmissionVersion,

                LatestSubmissionId = claim.Submissions
                    .OrderByDescending(s => s.AttemptNumber)
                    .Select(s => (Guid?)s.SubmissionId)
                    .FirstOrDefault(),

                SubmittedAt = claim.SubmittedAt,

                CreatedAt = claim.CreatedAt,

                RowVersion = Convert.ToBase64String(
                    claim.RowVersion),

                Documents = claim.Documents
                    .OrderBy(d => d.UploadedAt)
                    .Select(d => new ClaimDocumentDto
                    {
                        ClaimDocumentId =
                            d.ClaimDocumentId,

                        OriginalFileName =
                            d.OriginalFileName,

                        ContentType = d.ContentType,

                        FileSizeBytes = d.FileSizeBytes,

                        UploadedAt = d.UploadedAt,

                        SubmissionId = d.SubmissionId
                    })
                    .ToList(),

                StatusHistory = claim.StatusHistories
                    .OrderBy(h => h.ChangedAt)
                    .ThenBy(h => h.ClaimStatusHistoryId)
                    .Select(h => new ClaimHistoryDto
                    {
                        PreviousStatus =
                            h.PreviousStatus?.ToString(),

                        NewStatus = h.NewStatus.ToString(),

                        Remarks = h.Remarks,

                        ChangedAt = h.ChangedAt
                    })
                    .ToList()
            };
        }


        // ==========================================
        // 16. Common Helpers
        // ==========================================

        private static void Normalize(
            ClaimFieldsDto request)
        {
            request.ClaimReference =
                request.ClaimReference?.Trim()
                ?? string.Empty;

            request.Description =
                request.Description?.Trim()
                ?? string.Empty;
        }

        private static ServiceResult<T> Forbidden<T>()
        {
            return ServiceResult<T>.Fail(
                ServiceStatus.Forbidden,
                "You do not have permission " +
                "to perform this operation.");
        }

        private static ServiceResult<T> NotFound<T>()
        {
            return ServiceResult<T>.Fail(
                ServiceStatus.NotFound,
                "Claim not found.");
        }

        private static ServiceResult<T> Invalid<T>(
            string message)
        {
            return ServiceResult<T>.Fail(
                ServiceStatus.ValidationError,
                message);
        }

        private static ServiceResult<T> Conflict<T>(
            string message)
        {
            return ServiceResult<T>.Fail(
                ServiceStatus.Conflict,
                message);
        }

        private static ServiceResult<TOut>
            CopyFailure<TOut, TIn>(
                ServiceResult<TIn> result)
        {
            return ServiceResult<TOut>.Fail(
                result.Status,
                result.Error ?? "Operation failed.");
        }
    }
}