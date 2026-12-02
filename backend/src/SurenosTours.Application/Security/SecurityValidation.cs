using System.ComponentModel.DataAnnotations;

namespace SurenosTours.Application.Security;

public static class SecurityValidation
{
    public static SecurityFailure? Validate(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        if (results.Count == 0) return null;
        var errors = results.SelectMany(x => x.MemberNames.DefaultIfEmpty("request")
                .Select(member => (member, message: x.ErrorMessage ?? "Invalid value.")))
            .GroupBy(x => x.member).ToDictionary(x => x.Key, x => x.Select(y => y.message).ToArray());
        return new(SecurityError.Validation, "validation_failed", "Revise los campos enviados.", errors);
    }
}
