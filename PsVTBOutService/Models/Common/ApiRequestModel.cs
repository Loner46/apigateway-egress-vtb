namespace PsVTBOutService.Models.Common
{
    public class ApiRequestModel<T>
    {
        public T Data { get; set; }
        public string? Signature { get; set; }
    }
}
