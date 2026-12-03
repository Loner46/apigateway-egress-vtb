using Vasl.OutService.Core.Models;

namespace Vasl.OutService.Core.Security;

/// <summary>Проверка подписи <see cref="RecivePayModel.Key"/> по протоколу Vasl.</summary>
public interface IVaslSignatureValidator
{
    /// <summary>
    /// Проверяет Key запроса. Для pay передавать includeId = true
    /// (MD5(secret + partnerId + id)), иначе MD5(secret + partnerId).
    /// </summary>
    bool Validate(RecivePayModel request, bool includeId);
    bool Validate(PSRequest request, bool includeId);
}
