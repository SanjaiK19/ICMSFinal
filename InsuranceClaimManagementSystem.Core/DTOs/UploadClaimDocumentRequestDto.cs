using InsuranceClaimManagement.DTOs;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.DTOs
{
    public class UploadClaimDocumentRequestDto
        : ClaimVersionRequestDto
    {
        [Required(ErrorMessage =
            "Select a supporting document.")]
        public IFormFile? File { get; set; }
    }
}