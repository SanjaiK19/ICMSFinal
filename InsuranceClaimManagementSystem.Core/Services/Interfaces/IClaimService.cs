using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace InsuranceClaimManagement.Services.Interfaces
{
    public record ClaimFileDownload(
        Stream Content,
        string FileName);

    public interface IClaimService
    {
        Task<ServiceResult<List<ClaimDto>>> GetAllAsync(
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<ClaimDto>> GetByIdAsync(
            int id,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<ClaimDto>> CreateAsync(
            CreateClaimRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<ClaimDto>> UpdateAsync(
            int id,
            UpdateClaimRequestDto request,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<bool>> DeleteAsync(
            int id,
            string? rowVersion,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<ClaimDto>> UploadDocumentAsync(
            int id,
            IFormFile? file,
            string? rowVersion,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<ClaimDto>> RemoveDocumentAsync(
            int id,
            int documentId,
            string? rowVersion,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<ClaimFileDownload>> DownloadDocumentAsync(
            int id,
            int documentId,
            ClaimsPrincipal actor,
            CancellationToken ct = default);

        Task<ServiceResult<ClaimDto>> SubmitAsync(
            int id,
            string? rowVersion,
            ClaimsPrincipal actor,
            CancellationToken ct = default);
    }
}