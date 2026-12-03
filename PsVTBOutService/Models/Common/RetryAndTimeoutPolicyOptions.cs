namespace PsVTBOutService.Models.Common
{
    public class RetryPolicyOptions
    {
        public int MaxAttempts { get; set; }
        public int BaseDelayInSeconds { get; set; }
    }

    public class TimeoutPolicyOptions
    {
        public int TimeoutInSeconds { get; set; }
    }
}
