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
    [Route("api/policytypes")]
    [Authorize(
        AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme,
        Roles = RolesNames.Admin)]
    [Produces("application/json")]
    public class PolicyTypesApiController : ControllerBase
    {
        private readonly IPolicyTypeService
            _policyTypeService;

        public PolicyTypesApiController(
            IPolicyTypeService policyTypeService)
        {
            _policyTypeService = policyTypeService;
        }


        // ==========================================
        // GET: api/policytypes
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> GetAll(
            CancellationToken cancellationToken)
        {
            var result = await _policyTypeService
                .GetAllAsync(User, cancellationToken);

            return this.ToApiResult(result);
        }


        // ==========================================
        // GET: api/policytypes/1
        // ==========================================

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _policyTypeService
                .GetByIdAsync(
                    id,
                    User,
                    cancellationToken);

            return this.ToApiResult(result);
        }


        // ==========================================
        // POST: api/policytypes
        // ==========================================

        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] PolicyTypeRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _policyTypeService
                .CreateAsync(
                    request,
                    User,
                    cancellationToken);

            if (!result.Succeeded)
            {
                return this.ToApiResult(result);
            }

            return CreatedAtAction(
                nameof(GetById),
                new
                {
                    id = result.Value!.PolicyTypeId
                },
                result.Value);
        }


        // ==========================================
        // PUT: api/policytypes/1
        // ==========================================

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] PolicyTypeRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _policyTypeService
                .UpdateAsync(
                    id,
                    request,
                    User,
                    cancellationToken);

            return this.ToApiResult(result);
        }


        // ==========================================
        // DELETE: api/policytypes/1
        // ==========================================

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _policyTypeService
                .DeleteAsync(
                    id,
                    User,
                    cancellationToken);

            if (!result.Succeeded)
            {
                return this.ToApiResult(result);
            }

            return NoContent();
        }
    }
}