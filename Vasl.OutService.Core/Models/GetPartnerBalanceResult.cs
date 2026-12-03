namespace Vasl.OutService.Core.Models;

/// <summary>Ответ метода getbalance — баланс и овердрафт партнёра.</summary>
public sealed class GetPartnerBalanceResult
{
    public decimal Balance { get; set; }
    public decimal Overdraft { get; set; }
}
