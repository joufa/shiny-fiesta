using System.ComponentModel.DataAnnotations;

namespace Grades
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
    public class CustomNumberValidationAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null)
            {
                return new ValidationResult("Syötä arvosana.");
            }

            if (!(value is string stringValue))
            {
                return new ValidationResult("Arvosanan tulee olla numero.");
            }

            if (GradeParser.TryParse(stringValue, out _))
            {
                return ValidationResult.Success;
            }
            else
            {
                return new ValidationResult(GradeParser.ErrorMessage);
            }
        }

    }
}
