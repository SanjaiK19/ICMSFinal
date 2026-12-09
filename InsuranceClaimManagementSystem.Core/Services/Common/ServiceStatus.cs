namespace InsuranceClaimManagement.Services.Common
{
    public enum ServiceStatus
    {
        Success = 0,
        ValidationError = 1,
        NotFound = 2,
        Conflict = 3,
        Forbidden = 4
    }
}