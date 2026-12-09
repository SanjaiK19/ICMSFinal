using System.ComponentModel.DataAnnotations;

namespace InsuranceClaimManagement.Services.Common
{
    public static class ServiceValidation
    {
        public static string? GetError(object model)
        {
            var context = new ValidationContext(model);

            var results = new List<ValidationResult>();

            bool isValid = Validator.TryValidateObject(
                model,
                context,
                results,
                validateAllProperties: true);

            if (isValid)
            {
                return null;
            }

            return string.Join(
                " ",
                results.Select(r =>
                    r.ErrorMessage ?? "Invalid value."));
        }
    }
}