namespace Vasl.OutService.Core.Models;

/// <summary>
/// Ответ методов pay / checkpaymentstatus.
/// Result = 1 — принято/есть транзакция, -1 — отказ/нет транзакции.
/// Status = 1 в обработке, 2 успех, 3 отменён.
/// </summary>
public sealed class PSAnswer
{
    public int Result { get; set; }
    public string? Comment { get; set; }
    public string? TransactionId { get; set; }
    public int Status { get; set; }
    public string? PartnerTransactionId { get; set; }
}
