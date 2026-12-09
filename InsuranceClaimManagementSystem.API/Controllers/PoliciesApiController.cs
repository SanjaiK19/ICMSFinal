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
    [Route("api/policies")]
    [Authorize(
        AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme)]
    [Produces("application/json")]
    public class PoliciesApiController : ControllerBase
    {
        private readonly IPolicyService _service;

        public PoliciesApiController(
            IPolicyService service)
        {
            _service = service;
        }

        // GET: api/policies

        [HttpGet]
        [Authorize(Roles =
            RolesNames.Admin + "," + RolesNames.Policyholder)]
        public async Task<IActionResult> GetPolicies(
            CancellationToken ct)
        {
            var result = await _service.GetAllAsync(
                User, ct);

            return this.ToApiResult(result);
        }

        // GET: api/policies/1

        [HttpGet("{id:int}")]
        [Authorize(Roles =
            RolesNames.Admin + "," + RolesNames.Policyholder)]
        public async Task<IActionResult> GetById(
            int id, CancellationToken ct)
        {
            var result = await _service.GetByIdAsync(
                id, User, ct);

            return this.ToApiResult(result);
        }

        // POST: api/policies

        [HttpPost]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Create(
            [FromBody] CreatePolicyRequestDto request,
            CancellationToken ct)
        {
            var result = await _service.CreateAsync(
                request, User, ct);

            if (!result.Succeeded)
                return this.ToApiResult(result);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Value!.PolicyId },
                result.Value);
        }

        // PUT: api/policies/1

        [HttpPut("{id:int}")]
        [Authorize(Roles = RolesNames.Admin)]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdatePolicyRequestDto request,
            CancellationToken ct)
        {
            var result = await _service.UpdateAsync(
                id, request, User, ct);

            return this.ToApiResult(result);
        }

        // DELETE: api/policies/1?rowVersion=...

        [HttpDelete("{id:int}")]
        [Authorize(Roles = RolesNames.Admin)]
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
    }
}