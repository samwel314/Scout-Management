namespace ScoutManagement.Application.Common.Results
{
    public class Result
    {
        public bool IsSuccess { get; }
        public ResultError Error { get; }
        public string? Message { get; }

        protected Result(bool isSuccess, ResultError error, string? message)
        {
            IsSuccess = isSuccess;
            Error = error;
            Message = message;
        }

        public static Result Success()
            => new(true, ResultError.None, null);

        public static Result Failure(ResultError error, string message)
            => new(false, error, message);
    }

    public sealed class Result<T> : Result
    {
        public T? Value { get; }

        private Result(bool isSuccess, T? value, ResultError error, string? message)
            : base(isSuccess, error, message)
        {
            Value = value;
        }

        public static Result<T> Success(T value)
            => new(true, value, ResultError.None, null);

        public static new Result<T> Failure(ResultError error, string message)
            => new(false, default, error, message);
    }
}
