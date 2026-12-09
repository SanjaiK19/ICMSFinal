using InsuranceClaimManagement.Enums;
using InsuranceClaimManagement.Models;

namespace InsuranceClaimManagement.Services.Common
{
    public static class ClaimRules
    {
        public static string? Validate(
            Policy policy,
            string policyholderId,
            DateOnly incidentDate,
            decimal amount)
        {
            var today = DateOnly.FromDateTime(
                DateTime.UtcNow);

            if (policy.PolicyholderId != policyholderId)
            {
                return "The policy does not belong to this user.";
            }

            if (policy.Status != PolicyStatus.Active)
            {
                return "The insurance policy is not active.";
            }

            if (incidentDate > today)
            {
                return "Incident date cannot be in the future.";
            }

            if (incidentDate < policy.StartDate ||
                incidentDate > policy.EndDate)
            {
                return "Incident date must fall within " +
                       "the policy coverage period.";
            }

            if (amount <= 0 ||
                amount > 9999999999999999.99m ||
                decimal.Round(amount, 2) != amount)
            {
                return "Enter a valid positive claim amount.";
            }

            if (amount > policy.RemainingLimit)
            {
                return "Claim amount exceeds the remaining " +
                       "policy coverage.";
            }

            return null;
        }
    }
}