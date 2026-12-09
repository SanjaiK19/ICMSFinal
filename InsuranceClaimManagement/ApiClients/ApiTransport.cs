using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Globalization;
using System.Text.Json;
using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Services.Common;
using InsuranceClaimManagement.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.WebUtilities;

namespace InsuranceClaimManagement.ApiClients;

public sealed class ApiTransport(IHttpClientFactory factory, IHttpContextAccessor context)
{
    public static string Query(string path, string key, string? value) =>
        value is null ? path : QueryHelpers.AddQueryString(path, key, value);

    public static string ReportQuery(string path, ClaimReportFilterDto filter)
    {
        path = Query(path, "status", filter.Status?.ToString());
        path = Query(path, "policyTypeId", filter.PolicyTypeId?.ToString(CultureInfo.InvariantCulture));
        path = Query(path, "fromDate", filter.FromDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        return Query(path, "toDate", filter.ToDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    public async Task<ServiceResult<T>> SendAsync<T>(HttpMethod method, string path, object? body,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await SendAuthenticatedAsync(request, ct);
        if (!response.IsSuccessStatusCode) return await FailureAsync<T>(response, ct);
        if (response.StatusCode == HttpStatusCode.NoContent && typeof(T) == typeof(bool))
            return ServiceResult<T>.Ok((T)(object)true);
        var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
        if (value is null) throw new HttpRequestException("API returned an empty response.");
        return ServiceResult<T>.Ok(value);
    }

    public async Task<ServiceResult<ClaimDto>> UploadAsync(string path, IFormFile? file,
        string? rowVersion, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return ServiceResult<ClaimDto>.Fail(ServiceStatus.ValidationError, "Select a supporting document.");
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(rowVersion ?? string.Empty), "RowVersion");
        form.Add(new StreamContent(file.OpenReadStream()), "File", Path.GetFileName(file.FileName));
        request.Content = form;
        using var response = await SendAuthenticatedAsync(request, ct);
        if (!response.IsSuccessStatusCode) return await FailureAsync<ClaimDto>(response, ct);
        return ServiceResult<ClaimDto>.Ok(await response.Content.ReadFromJsonAsync<ClaimDto>(cancellationToken: ct)
            ?? throw new HttpRequestException("API returned an empty response."));
    }

    public async Task<ServiceResult<ClaimFileDownload>> DownloadAsync(string path, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        using var response = await SendAuthenticatedAsync(request, ct);
        if (!response.IsSuccessStatusCode) return await FailureAsync<ClaimFileDownload>(response, ct);
        // Existing business rule limits evidence to 5 MiB. Buffer before disposing HTTP response.
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        if (bytes.Length > 6 * 1024 * 1024) throw new HttpRequestException("Document exceeds download limit.");
        var name = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "document";
        return ServiceResult<ClaimFileDownload>.Ok(new ClaimFileDownload(new MemoryStream(bytes), Path.GetFileName(name)));
    }

    private async Task<HttpResponseMessage> SendAuthenticatedAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var http = context.HttpContext ?? throw new InvalidOperationException("No MVC request.");
        var token = await http.GetTokenAsync("access_token");
        if (!string.IsNullOrEmpty(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var client = factory.CreateClient("InsuranceApi");
        var response = await client.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            await http.SignOutAsync();
        return response;
    }

    private static async Task<ServiceResult<T>> FailureAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var status = response.StatusCode switch
        {
            HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity or HttpStatusCode.RequestEntityTooLarge => ServiceStatus.ValidationError,
            HttpStatusCode.NotFound => ServiceStatus.NotFound,
            HttpStatusCode.Conflict => ServiceStatus.Conflict,
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => ServiceStatus.Forbidden,
            _ => throw new HttpRequestException("Insurance API request failed.", null, response.StatusCode)
        };
        string message = status == ServiceStatus.Forbidden ? "Access denied or session expired." : "Request could not be completed.";
        if (status != ServiceStatus.Forbidden)
        {
            try
            {
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                if (json.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                    message = detail.GetString() ?? message;
                else if (json.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                    message = string.Join(" ", errors.EnumerateObject().Where(x => x.Value.ValueKind == JsonValueKind.Array)
                        .SelectMany(x => x.Value.EnumerateArray()).Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()));
            }
            catch (JsonException) { }
        }
        return ServiceResult<T>.Fail(status, message);
    }
}
