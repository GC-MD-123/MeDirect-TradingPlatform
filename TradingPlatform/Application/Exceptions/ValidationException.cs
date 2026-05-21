namespace TradingPlatform.Application.Exceptions
{
    public class ValidationException(string entity, IEnumerable<string> errors)
        : Exception($"{entity} validation failed.")
    {
        public string Entity { get; } = entity;
        public IReadOnlyList<string> Errors { get; } = [.. errors];
    }

    public class ValidationException<T>(IEnumerable<string> errors)
        : ValidationException(typeof(T).Name, errors);
}
