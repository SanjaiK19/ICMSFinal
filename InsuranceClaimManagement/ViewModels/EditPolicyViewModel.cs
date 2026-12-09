using InsuranceClaimManagement.DTOs;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace InsuranceClaimManagement.ViewModels
{
    public class EditPolicyViewModel
        : UpdatePolicyRequestDto
    {
        [BindNever]
        public int PolicyId { get; set; }

        [BindNever]
        public decimal UtilizedAmount { get; set; }
    }
}