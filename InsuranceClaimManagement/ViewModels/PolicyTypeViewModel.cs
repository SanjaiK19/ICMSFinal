using InsuranceClaimManagement.DTOs;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace InsuranceClaimManagement.ViewModels
{
    public class PolicyTypeViewModel
        : PolicyTypeRequestDto
    {
        [BindNever]
        public int PolicyTypeId { get; set; }
    }
}