namespace ScoutManagement.Web.Models.Common
{
    public sealed class AjaxResponse
    {
        public bool IsSuccess { get; init; }

        public string? Message { get; init; }
        public object? Data { get; init; }
        public Dictionary<string, string[]>? Errors { get; init; }
    }
}
