using InsuranceClaimManagement.DTOs;
using InsuranceClaimManagement.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InsuranceClaimManagement.ViewModels
{
    public class ClaimReportViewModel
    {
        public ClaimReportFilterDto Filter { get; set; }
            = new();

        public List<ClaimReportDto> Claims { get; set; }
            = new();

        public List<SelectListItem> PolicyTypes { get; set; }
            = new();

        public List<SelectListItem> StatusOptions =>
            Enum.GetValues<ClaimStatus>()
                .Select(s => new SelectListItem
                {
                    Value = ((int)s).ToString(),

                    Text = s.ToString(),

                    Selected = Filter.Status == s
                })
                .ToList();

        public int TotalRecords => Claims.Count;

        public decimal TotalClaimAmount =>
            Claims.Sum(c => c.ClaimAmount);

        public decimal TotalApprovedAmount =>
            Claims.Where(c =>
                    c.Status == ClaimStatus.Approved)
                .Sum(c => c.ApprovedAmount ?? 0m);
    }
}