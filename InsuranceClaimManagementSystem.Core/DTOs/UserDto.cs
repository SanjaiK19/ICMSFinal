using InsuranceClaimManagement.Constants;

namespace InsuranceClaimManagement.DTOs
{
    public class UserDto
    {
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public List<string> Roles { get; set; } = new();

        public bool CanManage =>
            Roles.Count == 1 &&
            (Roles[0] == RolesNames.Policyholder ||
             Roles[0] == RolesNames.Reviewer);
    }
}