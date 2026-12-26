using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace TripPlanner.Validation
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public sealed class DateAfterAttribute(string otherProperty) : ValidationAttribute, IClientModelValidator
    {
        public string OtherProperty { get; } = otherProperty;

        public bool AllowEqual { get; set; }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not DateTime endDate)
            {
                return ValidationResult.Success;
            }

            var otherPropInfo = validationContext.ObjectType.GetProperty(OtherProperty);
            if (otherPropInfo is null)
            {
                return ValidationResult.Success;
            }

            if (otherPropInfo.GetValue(validationContext.ObjectInstance) is not DateTime startDate)
            {
                return ValidationResult.Success;
            }

            var isInvalid = AllowEqual
                ? endDate.Date < startDate.Date
                : endDate <= startDate;

            if (isInvalid)
            {
                var memberNames = string.IsNullOrEmpty(validationContext.MemberName)
                    ? null
                    : new[] { validationContext.MemberName };

                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), memberNames);
            }

            return ValidationResult.Success;
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var errorMessage = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
            context.Attributes.TryAdd("data-val", "true");
            context.Attributes.TryAdd("data-val-dateafter", errorMessage);
            context.Attributes.TryAdd("data-val-dateafter-other", OtherProperty);
            context.Attributes.TryAdd("data-val-dateafter-allowequal", AllowEqual ? "true" : "false");
        }
    }
}
