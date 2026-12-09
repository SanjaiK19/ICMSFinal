using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Extensions;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagement.Controllers.Api
{
    [ApiController]
    [Route("api/claim-administration")]
    [Authorize(
        AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme,
        Roles = RolesNames.Admin)]
    public class ClaimAdministrationApiController
        : ControllerBase
    {
        private readonly IReviewService _reviews;

        public ClaimAdministrationApiController(
            IReviewService reviews)
        {
            _reviews = reviews;
        }

        // POST: api/claim-administration/1/assign

        [HttpPost("{claimId:int}/assign")]
        public async Task<IActionResult> Assign(
            int claimId,
            [FromBody] AssignReviewerRequestDto request,
            CancellationToken ct)
        {
            var result = await _reviews.AssignReviewerAsync(
                claimId, request, User, ct);

            if (!result.Succeeded)
                return this.ToApiResult(result);

            return NoContent();
        }

        // POST: api/claim-administration/1/decision

        [HttpPost("{claimId:int}/decision")]
        public async Task<IActionResult> Decide(
            int claimId,
            [FromBody] ClaimDecisionRequestDto request,
            CancellationToken ct)
        {
            var result = await _reviews.DecideAsync(
                claimId, request, User, ct);

            if (!result.Succeeded)
                return this.ToApiResult(result);

            return NoContent();
        }
    }
}