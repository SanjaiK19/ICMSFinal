using InsuranceClaimManagement.DTOs;
using System.Globalization;
using System.Text;

namespace InsuranceClaimManagement.Services.Common
{
    public static class ReportCsvExporter
    {
        public static byte[] ExportClaims(
            IEnumerable<ClaimReportDto> claims)
        {
            var csv = new StringBuilder();

            csv.Append(
                "ClaimId,ClaimReference,PolicyNumber," +
                "PolicyType,Policyholder,IncidentDate," +
                "CreatedAtUtc,SubmittedAtUtc,ClaimAmount," +
                "ApprovedAmount,Status\r\n");

            foreach (var claim in claims)
            {
                var fields = new[]
                {
                    claim.ClaimId.ToString(
                        CultureInfo.InvariantCulture),

                    Escape(claim.ClaimReference),

                    Escape(claim.PolicyNumber),

                    Escape(claim.PolicyType),

                    Escape(claim.PolicyholderName),

                    claim.IncidentDate.ToString(
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture),

                    claim.CreatedAt.ToUniversalTime()
                        .ToString(
                            "O",
                            CultureInfo.InvariantCulture),

                    claim.SubmittedAt?.ToUniversalTime()
                        .ToString(
                            "O",
                            CultureInfo.InvariantCulture)
                        ?? string.Empty,

                    claim.ClaimAmount.ToString(
                        "0.00",
                        CultureInfo.InvariantCulture),

                    claim.ApprovedAmount?.ToString(
                        "0.00",
                        CultureInfo.InvariantCulture)
                        ?? string.Empty,

                    Escape(claim.Status.ToString())
                };

                csv.Append(string.Join(",", fields));

                csv.Append("\r\n");
            }

            // Include UTF-8 BOM for Excel compatibility.

            var encoding = new UTF8Encoding(true);

            return encoding.GetPreamble()
                .Concat(encoding.GetBytes(csv.ToString()))
                .ToArray();
        }

        private static string Escape(string? value)
        {
            value ??= string.Empty;

            var trimmed = value.TrimStart()
                .TrimStart('\uFEFF')
                .TrimStart();

            // Reduce spreadsheet formula injection risk.

            const string formulaPrefixes = "=+-@＝＋－＠";

            if ((trimmed.Length > 0 &&
                 formulaPrefixes.Contains(trimmed[0])) ||
                (value.Length > 0 &&
                 char.IsControl(value[0])))
            {
                value = "'" + value;
            }

            // Escape embedded double quotes.

            return "\"" +
                   value.Replace("\"", "\"\"") +
                   "\"";
        }
    }
}