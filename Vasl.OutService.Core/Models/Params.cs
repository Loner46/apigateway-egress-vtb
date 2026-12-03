namespace Vasl.OutService.Core.Models;

/// <summary>Дополнительный параметр запроса/ответа (comment/value пара).</summary>
public sealed class Params
{
    public string Comment { get; set; } = string.Empty;
    public string Values { get; set; } = string.Empty;
}
