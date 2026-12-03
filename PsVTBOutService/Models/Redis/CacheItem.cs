namespace PsVTBOutService.Models.Redis
{
    public class CacheItem<T>
    {
        public string Key { get; set; } = default!;
        public T Value { get; set; } = default!;
        public TimeSpan? Ttl { get; set; }
    }
}
