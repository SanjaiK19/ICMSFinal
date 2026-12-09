using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace InsuranceClaimManagement.Controllers
{
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class ErrorsController : Controller
    {
        // ==========================================
        // Unexpected exceptions
        // ==========================================

        [Route("Errors/Unexpected")]
        public IActionResult Unexpected()
        {
            var feature = HttpContext.Features
                .Get<IExceptionHandlerPathFeature>();

            var originalPath = feature?.Path
                ?? Request.Path.Value
                ?? string.Empty;

            int code =
                feature?.Error is BadHttpRequestException bad
                    ? bad.StatusCode
                    : StatusCodes.Status500InternalServerError;

            return CreateErrorResponse(
                code, originalPath);
        }


        // ==========================================
        // HTTP status errors
        // ==========================================

        [Route("Errors/Status/{code:int}")]
        public IActionResult StatusPage(int code)
        {
            var feature = HttpContext.Features
                .Get<IStatusCodeReExecuteFeature>();

            var originalPath = feature?.OriginalPath
                ?? Request.Path.Value
                ?? string.Empty;

            if (code < 400 || code > 599)
            {
                code = StatusCodes.Status404NotFound;
            }

            return CreateErrorResponse(
                code, originalPath);
        }


        // ==========================================
        // Generate MVC or API response
        // ==========================================

        private IActionResult CreateErrorResponse(
            int code,
            string originalPath)
        {
            var error = code switch
            {
                400 => (
                    "Invalid Request",
                    "The request contains invalid information."),

                401 => (
                    "Authentication Required",
                    "Please sign in to continue."),

                403 => (
                    "Access Denied",
                    "You do not have permission " +
                    "to access this resource."),

                404 => (
                    "Page Not Found",
                    "The requested resource could not be found."),

                405 => (
                    "Method Not Allowed",
                    "This operation is not supported."),

                409 => (
                    "Operation Conflict",
                    "The record may have changed. " +
                    "Reload the page and try again."),

                413 => (
                    "Request Too Large",
                    "The uploaded content exceeds " +
                    "the permitted size."),

                >= 500 => (
                    "Something Went Wrong",
                    "An unexpected error occurred. " +
                    "Please try again later."),

                _ => (
                    "Unable to Complete Request",
                    "The requested operation could not be completed.")
            };

            var traceId =
                Activity.Current?.Id
                ?? HttpContext.TraceIdentifier;

            Response.StatusCode = code;

            Response.Headers["Cache-Control"] =
                "no-store";

            bool isApi = new PathString(originalPath)
                .StartsWithSegments("/api");

            if (isApi)
            {
                var problem = new ProblemDetails
                {
                    Status = code,

                    Title = error.Item1,

                    Detail = error.Item2
                };

                problem.Extensions["traceId"] = traceId;

                var result = new ObjectResult(problem)
                {
                    StatusCode = code
                };

                result.ContentTypes.Add(
                    "application/problem+json");

                return result;
            }

            var model = new ErrorPageViewModel
            {
                StatusCode = code,

                Title = error.Item1,

                Message = error.Item2,

                TraceId = traceId
            };

            return View("Index", model);
        }
    }
}