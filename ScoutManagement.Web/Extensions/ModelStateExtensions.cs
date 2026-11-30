using Microsoft.AspNetCore.Mvc.ModelBinding;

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
    }
}
