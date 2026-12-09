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
    [Route("api/users")]
    [Authorize(
        AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme,
        Roles = RolesNames.Admin)]
    [Produces("application/json")]
    public class UsersApiController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersApiController(IUserService userService)
        {
            _userService = userService;
        }


        // ==========================================
        // GET: api/users
        // GET: api/users?search=demo
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? search,
            CancellationToken cancellationToken)
        {
            var result = await _userService.GetAllAsync(
                User,
                search,
                cancellationToken);

            return this.ToApiResult(result);
        }


        // ==========================================
        // GET: api/users/id
        // ==========================================

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(
            string id,
            CancellationToken cancellationToken)
        {
            var result = await _userService.GetByIdAsync(
                id,
                User,
                cancellationToken);

            return this.ToApiResult(result);
        }


        // ==========================================
        // POST: api/users
        // ==========================================

        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] CreateUserRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _userService.CreateAsync(
                request,
                User,
                cancellationToken);

            if (!result.Succeeded)
            {
                return this.ToApiResult(result);
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Value!.Id },
                result.Value);
        }


        // ==========================================
        // PUT: api/users/id
        // ==========================================

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            string id,
            [FromBody] UpdateUserRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _userService.UpdateAsync(
                id,
                request,
                User,
                cancellationToken);

            return this.ToApiResult(result);
        }


        // ==========================================
        // PUT: api/users/id/status
        // ==========================================

        [HttpPut("{id}/status")]
        public async Task<IActionResult> SetStatus(
            string id,
            [FromBody] UserStatusRequestDto request,
            CancellationToken cancellationToken)
        {
            if (!request.IsActive.HasValue)
            {
                return BadRequest(
                    "Account status is required.");
            }

            var result = await _userService.SetActiveAsync(
                id,
                request.IsActive.Value,
                User,
                cancellationToken);

            return this.ToApiResult(result);
        }
    }
}