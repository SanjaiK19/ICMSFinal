using InsuranceClaimManagement.Services.Common;

namespace InsuranceClaimManagement.Services.Common
{
    public class ServiceResult<T>
    {
        public ServiceStatus Status { get; private set; }

        public T? Value { get; private set; }

        public string? Error { get; private set; }

        public bool Succeeded =>
            Status == ServiceStatus.Success;

        private ServiceResult()
        {
        }

        public static ServiceResult<T> Ok(T value)
        {
            return new ServiceResult<T>
            {
                Status = ServiceStatus.Success,
                Value = value
            };
        }

        public static ServiceResult<T> Fail(
            ServiceStatus status,
            string error)
        {
            return new ServiceResult<T>
            {
                Status = status,
                Error = error
            };
        }
    }
}