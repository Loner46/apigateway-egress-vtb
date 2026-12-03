namespace PsVTBOutService.Exceptions
{
    /// <summary>
    /// Exception thrown when VTB integration fails
    /// </summary>
    public class VTBIntegrationException : Exception
    {
        public int ErrorCode { get; set; }
        public string ErrorMessage { get; set; }

        public VTBIntegrationException(string message, int code = 0, string errorMsg = "")
            : base(message)
        {
            ErrorCode = code;
            ErrorMessage = errorMsg;
        }
    }
}
