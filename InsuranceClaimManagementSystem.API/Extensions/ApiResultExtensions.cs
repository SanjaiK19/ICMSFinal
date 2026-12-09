using InsuranceClaimManagement.Services.Common;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagement.Extensions
{
    public static class ApiResultExtensions
    {
        public static IActionResult ToApiResult<T>(
            this ControllerBase controller,
            ServiceResult<T> result)
        {
            if (result.Succeeded)
            {
                return controller.Ok(result.Value);
            }

            int statusCode = result.Status switch
            {
                ServiceStatus.ValidationError =>
                    StatusCodes.Status400BadRequest,

                ServiceStatus.NotFound =>
                    StatusCodes.Status404NotFound,

                ServiceStatus.Conflict =>
                    StatusCodes.Status409Conflict,

                ServiceStatus.Forbidden =>
                    StatusCodes.Status403Forbidden,

                _ =>
                    StatusCodes.Status500InternalServerError
            };

            return controller.Problem(
                statusCode: statusCode,
                detail: statusCode == 500
                    ? "An unexpected error occurred."
                    : result.Error);
        }
    }
}