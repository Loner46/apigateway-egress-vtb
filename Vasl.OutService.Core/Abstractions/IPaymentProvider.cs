using Vasl.OutService.Core.Models;

namespace Vasl.OutService.Core.Abstractions;

/// <summary>
/// Контракт, который реализует каждый конкретный out-сервис (VTB, Hanpass и т.д.).
/// Ядро (Vasl.OutService.Core) обслуживает HTTP-эндпоинты и вызывает эти методы.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>checkaccount — проверка получателя / возможности платежа.</summary>
    Task<CheckAccountResponse> CheckAccountAsync(PSRequest request, CancellationToken ct = default);

    /// <summary>pay — подтверждение платежа.</summary>
    Task<PSAnswer> PayAsync(RecivePayModel request, CancellationToken ct = default);

    /// <summary>checkpaymentstatus — финальный статус операции.</summary>
    Task<PSAnswer> CheckPaymentStatusAsync(RecivePayModel request, CancellationToken ct = default);

    /// <summary>getbalance — баланс партнёра.</summary>
    Task<GetPartnerBalanceResult> GetBalanceAsync(RecivePayModel request, CancellationToken ct = default);
}
