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
    [Route("api/reviews")]
    [Authorize(
        AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme,
        Roles = RolesNames.Reviewer)]
    public class ReviewsApiController : ControllerBase
    {
        private readonly IClaimService _claims;

        private readonly IReviewService _reviews;

        public ReviewsApiController(
            IClaimService claims,
            IReviewService reviews)
        {
            _claims = claims;
            _reviews = reviews;
        }

        // GET: api/reviews/assigned

        [HttpGet("assigned")]
        public async Task<IActionResult> GetAssigned(
            CancellationToken ct)
        {
            return this.ToApiResult(
                await _claims.GetAllAsync(User, ct));
        }

        // POST: api/reviews/1

        [HttpPost("{claimId:int}")]
        public async Task<IActionResult> Review(
            int claimId,
            [FromBody] ClaimReviewRequestDto request,
            CancellationToken ct)
        {
            var result = await _reviews.ReviewAsync(
                claimId, request, User, ct);

            if (!result.Succeeded)
                return this.ToApiResult(result);

            return NoContent();
        }
    }
}