namespace PsVTBOutService.Exceptions
{
    /// <summary>
    /// Exception thrown when input validation fails
    /// </summary>
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }
}
