using InsuranceClaimManagement.DTOs;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InsuranceClaimManagement.ViewModels
{
    public class AssignReviewerViewModel
    {
        public ClaimDto Claim { get; set; } = new();

        public List<SelectListItem> Reviewers { get; set; }
            = new();
    }
}