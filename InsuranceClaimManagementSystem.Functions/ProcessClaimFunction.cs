using System.Net;
using System.Text.Json;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InsuranceClaimManagement.Functions;

public sealed class ProcessClaimFunction(ClaimSubmissionProcessor processor, ILogger<ProcessClaimFunction> logger)
{
    [Function("ProcessClaim")]
    public async Task<HttpResponseData> Run([HttpTrigger(AuthorizationLevel.Function, "post", Route = "claims/process")] HttpRequestData request,
        CancellationToken ct)
    {
        ProcessClaimRequest? input;
        try { input = await JsonSerializer.DeserializeAsync<ProcessClaimRequest>(request.Body, new JsonSerializerOptions(JsonSerializerDefaults.Web), ct); }
        catch (JsonException) { return request.CreateResponse(HttpStatusCode.BadRequest); }
        if (input is null || !Guid.TryParse(input.SubmissionId, out var submissionId) || submissionId == Guid.Empty) return request.CreateResponse(HttpStatusCode.BadRequest);
        try
        {
            var outcome = await processor.ProcessAsync(submissionId, ct);
            if (outcome is null)
            {
                // Event may arrive before SQL commit. Logic App must retry 503.
                var retry = request.CreateResponse(HttpStatusCode.ServiceUnavailable);
                retry.Headers.Add("Retry-After", "10");
                return retry;
            }
            var response = request.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Cache-Control", "no-store");
            response.Headers.Add("Content-Type", "application/json; charset=utf-8");
            await response.Body.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(outcome, new JsonSerializerOptions(JsonSerializerDefaults.Web)), ct);
            return response;
        }
        catch (Exception ex) when (ex is DbUpdateException or Microsoft.Data.SqlClient.SqlException or Azure.RequestFailedException or IOException)
        {
            logger.LogWarning(ex, "Claim processing failed for submission {SubmissionId}; retry required.", input.SubmissionId);
            return request.CreateResponse(HttpStatusCode.ServiceUnavailable);
        }
    }
}
