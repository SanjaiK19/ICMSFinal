namespace InsuranceClaimManagement.ViewModels
{
    public class ErrorPageViewModel
    {
        public int StatusCode { get; set; }

        public string Title { get; set; }
            = string.Empty;

        public string Message { get; set; }
            = string.Empty;

        public string TraceId { get; set; }
            = string.Empty;
    }
}