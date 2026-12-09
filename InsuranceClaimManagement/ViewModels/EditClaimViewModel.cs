using InsuranceClaimManagement.DTOs;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace InsuranceClaimManagement.ViewModels
{
    public class EditClaimViewModel
        : UpdateClaimRequestDto
    {
        [BindNever]
        public int ClaimId { get; set; }

        [BindNever]
        public string? PolicyNumber { get; set; }

        [BindNever]
        public decimal RemainingPolicyLimit { get; set; }
    }
}