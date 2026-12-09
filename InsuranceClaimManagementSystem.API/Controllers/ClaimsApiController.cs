using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Extensions;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagementSystem.Controllers.Api
{
    [ApiController]
    [Route("api/claims")]
    [Authorize(
    AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme,
    Roles = RolesNames.Admin + "," +
            RolesNames.Policyholder + "," +
            RolesNames.Reviewer)]
    public class ClaimsApiController : ControllerBase
    {
        private readonly IClaimService _service;

        public ClaimsApiController(
            IClaimService service)
        {
            _service = service;
        }


        // GET: api/claims

        [HttpGet]
        public async Task<IActionResult> GetAll(
            CancellationToken ct)
        {
            return this.ToApiResult(
                await _service.GetAllAsync(User, ct));
        }


        // GET: api/claims/1

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(
            int id,
            CancellationToken ct)
        {
            return this.ToApiResult(
                await _service.GetByIdAsync(id, User, ct));
        }


        // POST: api/claims

        [HttpPost]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Create(
            [FromBody] CreateClaimRequestDto request,
            CancellationToken ct)
        {
            var result = await _service.CreateAsync(
                request, User, ct);

            if (!result.Succeeded)
                return this.ToApiResult(result);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Value!.ClaimId },
                result.Value);
        }


        // PUT: api/claims/1

        [HttpPut("{id:int}")]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdateClaimRequestDto request,
            CancellationToken ct)
        {
            return this.ToApiResult(
                await _service.UpdateAsync(
                    id, request, User, ct));
        }


        // DELETE: api/claims/1?rowVersion=...

        [HttpDelete("{id:int}")]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Delete(
            int id,
            [FromQuery] string? rowVersion,
            CancellationToken ct)
        {
            var result = await _service.DeleteAsync(
                id, rowVersion, User, ct);

            if (!result.Succeeded)
                return this.ToApiResult(result);

            return NoContent();
        }


        // POST: api/claims/1/documents

        [HttpPost("{id:int}/documents")]
        [Authorize(Roles = RolesNames.Policyholder)]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [RequestFormLimits(
            MultipartBodyLengthLimit = 6 * 1024 * 1024)]
        public async Task<IActionResult> UploadDocument(
            int id,
            [FromForm] UploadClaimDocumentRequestDto request,
            CancellationToken ct)
        {
            return this.ToApiResult(
                await _service.UploadDocumentAsync(
                    id,
                    request.File,
                    request.RowVersion,
                    User,
                    ct));
        }


        // DELETE: api/claims/1/documents/2

        [HttpDelete("{id:int}/documents/{documentId:int}")]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> RemoveDocument(
            int id,
            int documentId,
            [FromQuery] string? rowVersion,
            CancellationToken ct)
        {
            return this.ToApiResult(
                await _service.RemoveDocumentAsync(
                    id,
                    documentId,
                    rowVersion,
                    User,
                    ct));
        }


        // GET: api/claims/1/documents/2

        [HttpGet("{id:int}/documents/{documentId:int}")]
        public async Task<IActionResult> DownloadDocument(
            int id,
            int documentId,
            CancellationToken ct)
        {
            var result = await _service.DownloadDocumentAsync(
                id, documentId, User, ct);

            if (!result.Succeeded)
                return this.ToApiResult(result);

            var file = result.Value!;

            Response.Headers["X-Content-Type-Options"] =
                "nosniff";

            Response.Headers["Cache-Control"] =
                "no-store";

            return File(
                file.Content,
                "application/octet-stream",
                file.FileName);
        }


        // POST: api/claims/1/submit

        [HttpPost("{id:int}/submit")]
        [Authorize(Roles = RolesNames.Policyholder)]
        public async Task<IActionResult> Submit(
            int id,
            [FromBody] ClaimVersionRequestDto request,
            CancellationToken ct)
        {
            return this.ToApiResult(
                await _service.SubmitAsync(
                    id,
                    request.RowVersion,
                    User,
                    ct));
        }
    }
}