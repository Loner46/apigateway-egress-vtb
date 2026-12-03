namespace Vasl.OutService.Core.Models;

/// <summary>Ответ метода checkaccount. Result = 1 — аккаунт найден, -1 — перевод запрещён.</summary>
public sealed class CheckAccountResponse
{
    public int Result { get; set; }
    public string? Comment { get; set; }
    public List<CheckAccountParams> Params { get; set; } = new();
}

/// <summary>Элемент дополнительной информации о получателе (Fio, IsIdentified, PassportId и т.п.).</summary>
public sealed class CheckAccountParams
{
    public string Comment { get; set; } = string.Empty;
    public decimal FixAmount { get; set; }
    public string? ContractNumber { get; set; }
}
