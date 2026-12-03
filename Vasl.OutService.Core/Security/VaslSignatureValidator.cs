using Microsoft.Extensions.Options;
using Vasl.OutService.Core.Configuration;
using Vasl.OutService.Core.Models;

namespace Vasl.OutService.Core.Security;

/// <inheritdoc />
public sealed class VaslSignatureValidator : IVaslSignatureValidator
{
    private readonly VaslOutServiceOptions _options;

    public VaslSignatureValidator(IOptions<VaslOutServiceOptions> options)
    {
        _options = options.Value;
    }

    public bool Validate(RecivePayModel request, bool includeId)
    {
        if (!_options.ValidateSignature)
            return true;

        if (!_options.PartnerSecrets.TryGetValue(request.PartnerId, out var secret) || string.IsNullOrEmpty(secret))
            return false;

        var expected = includeId
            ? VaslSignature.Compute(secret, request.PartnerId, request.Id)
            : VaslSignature.Compute(secret, request.PartnerId);

        return string.Equals(expected, request.Key, StringComparison.OrdinalIgnoreCase);
    }

    public bool Validate(PSRequest request, bool includeId)
    {
        if (!_options.ValidateSignature)
            return true;

        if (!_options.PartnerSecrets.TryGetValue(request.IncomePartnerId, out var secret) || string.IsNullOrEmpty(secret))
            return false;

        var expected = includeId
            ? VaslSignature.Compute(secret, request.IncomePartnerId, request.Id.ToString())
            : VaslSignature.Compute(secret, request.IncomePartnerId);

        return string.Equals(expected, request.Key, StringComparison.OrdinalIgnoreCase);
    }
}
