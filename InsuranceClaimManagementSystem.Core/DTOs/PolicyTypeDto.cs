namespace InsuranceClaimManagement.DTOs
{
    public class PolicyTypeDto
    {
        public int PolicyTypeId { get; set; }

        public string Name { get; set; }
            = string.Empty;

        public string? Description { get; set; }

        public bool IsActive { get; set; }
    }
}