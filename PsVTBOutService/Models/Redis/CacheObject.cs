using PsVTBOutService.Models.Check;
using PsVTBOutService.Models.Pay;
using PsVTBOutService.Models.Search;

namespace PsVTBOutService.Models.Redis
{
    public sealed record CacheObject
    {
        public string? PhoneNumber { get; set; }
        public string? FIO { get; set; }
        public string? ServiceId { get; set; }
        public Guid TransferOperationId { get; set; }
        public string? VtbOperationId { get; set; }
        public SearchResponse? SearchResponse { get; set; }
        public CheckResponse? CheckResponse { get; set; }
        public PayResponse? PayResponse { get; set; }
        public bool PayCompleted { get; set; } = false;
    }
}
