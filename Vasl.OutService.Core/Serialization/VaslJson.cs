using System.Text.Encodings.Web;
using System.Text.Json;

namespace Vasl.OutService.Core.Serialization;

/// <summary>Единые настройки JSON для контракта Vasl (PascalCase, регистронезависимый вход).</summary>
public static class VaslJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,  // camelCase на выход (result, comment, transactionId, status)
        PropertyNameCaseInsensitive = true,                 // принимаем любой регистр на вход
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never,
        // некоторые партнёры присылают числовые поля (ServiceId и т.п.) строкой — принимаем оба варианта.
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
        // не экранировать кириллицу и т.п. в \uXXXX — отдавать как есть (комментарии/ФИО читаемы в ответе и логах).
        Encoder = JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All)
    };
}
