using System.Security.Cryptography;
using System.Text;

namespace Vasl.OutService.Core.Security;

/// <summary>
/// Подпись Vasl API: MD5(secret_key + partnerId) для большинства методов
/// и MD5(secret_key + partnerId + id) для pay.
/// </summary>
public static class VaslSignature
{
    /// <summary>MD5(secret_key + partnerId) — checkaccount / checkpaymentstatus / getbalance.</summary>
    public static string Compute(string secretKey, int partnerId)
        => Md5(secretKey + partnerId);

    /// <summary>MD5(secret_key + partnerId + id) — pay.</summary>
    public static string Compute(string secretKey, int partnerId, string id)
        => Md5(secretKey + partnerId + id);

    public static string Md5(string input)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
            sb.Append(b.ToString("x2"));
        return sb.ToString();
    }
}
