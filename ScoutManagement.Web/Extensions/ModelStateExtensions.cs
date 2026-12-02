using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace ScoutManagement.Web.Extensions
{
    public static class ModelStateExtensions
    {
        public static Dictionary<string, string[]> ToErrorDictionary(
            this ModelStateDictionary modelState)
        {
            return modelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(error => error.ErrorMessage)
                        .ToArray());
        }

        public static Dictionary<string, string[]> ToErrorDictionary(
            this ModelStateDictionary modelState,
            IStringLocalizer localizer)
        {
            return modelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(error =>
                        {
                            var localized = localizer[error.ErrorMessage];

                            return localized.ResourceNotFound
                                ? error.ErrorMessage
                                : localized.Value;
                        })
                        .ToArray());
        }
    }
}