using InsuranceClaimManagement.DTOs;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace InsuranceClaimManagement.ViewModels
{
    public class EditUserViewModel : UpdateUserRequestDto
    {
        [BindNever]
        public string? Id { get; set; }

        [BindNever]
        public string? Email { get; set; }

        [BindNever]
        public string? Role { get; set; }
    }
}