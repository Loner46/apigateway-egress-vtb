namespace PsVTBOutService.Models.Common
{
    public class CurrencyRate
    {
        public int id { get; set; }
        public string rate_begin { get; set; }
        public string currency_code { get; set; }
        public int type { get; set; }
        public decimal value_buy { get; set; }
        public decimal value_sell { get; set; }
        public bool is_rate_increase { get; set; }
    }
}
